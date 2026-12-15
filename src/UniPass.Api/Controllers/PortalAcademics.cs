using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using UniPass.Api.Application;
using UniPass.Api.Contracts;
using UniPass.Api.Data;
using UniPass.Api.Domain;
using UniPass.Api.Middleware;

namespace UniPass.Api.Controllers;

public sealed partial class PortalController
{

    private void History(string kind,string description) =>
        db.AcademicChanges.Add(new(){Kind=kind,Description=description,OccurredUtc=Now});

    public sealed record Person(long? Id,[Required,RegularExpression("Student|Teacher")]string Role,
        [Required,StringLength(160)]string Name,long? UnitId,[StringLength(100)]string? Designation,bool? Active);

    [HttpPost("person"),Authorize(Policy=Admin)]
    public Task<Receipt> Register(Person body,[FromServices] Microsoft.AspNetCore.Identity.UserManager<Account> users) =>
        Commit(AuditAction.PersonChanged,body.Role,async ()=>{
            var student=body.Role==StudentRole;
            Require(body.Id==null ? body.Active!=false : body.Active!=null,400);
            var code=(student?"S":"T")+"-"+Guid.NewGuid().ToString("N").ToUpperInvariant();
            long person;
            if(student){
                Require(body.Designation==null,400);
                var row=body.Id==null ? new Student{InstitutionalId=code,DisplayName=body.Name.Trim()} :
                    await db.Students.SingleOrDefaultAsync(x=>x.Id==body.Id,Ct)??throw new ApiException(404);
                if(body.Id==null)db.Students.Add(row);
                row.DisplayName=body.Name.Trim();
                row.Active=body.Active??true;
                row.ProgramId=body.UnitId;
                await db.SaveChangesAsync(Ct);
                person=row.Id;
            }else{
                var row=body.Id==null ? new Teacher{InstitutionalId=code,DisplayName=body.Name.Trim()} :
                    await db.Teachers.SingleOrDefaultAsync(x=>x.Id==body.Id,Ct)??throw new ApiException(404);
                if(body.Id==null)db.Teachers.Add(row);
                row.DisplayName=body.Name.Trim();
                row.Active=body.Active??true;
                row.DepartmentId=body.UnitId;
                row.Designation=body.Designation?.Trim();
                await db.SaveChangesAsync(Ct);
                person=row.Id;
            }
            var linked=await db.Users.SingleOrDefaultAsync(x=>student?x.StudentId==person:x.TeacherId==person,Ct);
            if(linked!=null && body.Active==false) Accounts.Check(await users.UpdateSecurityStampAsync(linked));
            if(linked!=null)Notify(linked.Id,"Academic","Your university profile was updated.");
            History(body.Role,$"{body.Role} {person} · {(body.Id==null?"Registered":body.Active==false?"Inactive":"Updated and active")}");
            return person;
        });

    public sealed record Catalogue([Required,RegularExpression("Department|Program|Room|Term|Course|Offering")]string Kind,
        [StringLength(100)]string? Name,[StringLength(32)]string? Code,[StringLength(32)]string? Term,
        [StringLength(32)]string? Section,long? DepartmentId,DateOnly? Start,DateOnly? End);

    [HttpPost("catalogue"),Authorize(Policy=Admin)]
    public Task<Receipt> Define(Catalogue b)=>Commit(AuditAction.AcademicChanged,b.Kind,async ()=>{
        static string Text(string? value)=>string.IsNullOrWhiteSpace(value)?throw new ApiException(400):value.Trim();
        Func<string> key;
        switch(b.Kind){
            case "Department":
                var dept=db.Departments.Add(new(){Name=Text(b.Name)}).Entity;
                key=()=>dept.Id.ToString(); break;
            case "Program":
                var program=db.StudyPrograms.Add(new(){Name=Text(b.Name), DepartmentId=b.DepartmentId??throw new ApiException(400)}).Entity;
                key=()=>program.Id.ToString(); break;
            case "Room":
                Require(Text(b.Name).Length<=80,400);
                var room=db.Classrooms.Add(new(){Name=Text(b.Name)}).Entity;
                key=()=>room.Id.ToString();break;
            case "Term":
                Require(b.Start.HasValue && b.Start.Value!=default && b.Start<=b.End,400);
                var term=db.Terms.Add(new(){Code=Text(b.Code),Start=b.Start!.Value,End=b.End!.Value}).Entity;
                key=()=>term.Code;break;
            case "Course":
                var course=db.Courses.Add(new(){Code=Text(b.Code),Name=Text(b.Name)}).Entity;
                key=()=>course.Code;break;
            default:
                var cc=Text(b.Code);var tc=Text(b.Term);
                Require(await db.Terms.AnyAsync(x=>x.Code==tc,Ct) && await db.Courses.AnyAsync(x=>x.Code==cc,Ct),400);
                var offering=db.CourseOfferings.Add(new(){CourseCode=cc,TermCode=tc,SectionCode=Text(b.Section)}).Entity;
                key=()=>offering.Id.ToString();break;
        }
        await db.SaveChangesAsync(Ct);
        History(b.Kind,$"Created {b.Kind} {key()}");
        return key();
    });

    public sealed record Link([Required,RegularExpression("Student|Teacher")]string Role,long PersonId,long OfferingId);
    [HttpPost("assign"),Authorize(Policy=Admin)]
    public Task<Receipt> Assign(Link b)=>Commit(AuditAction.AcademicChanged,"Offering",async ()=>{
        Require(await db.CourseOfferings.AnyAsync(o=>o.Id==b.OfferingId,Ct),400);
        var student=b.Role==StudentRole;
        if(student){
            Require(await db.Students.AnyAsync(x=>x.Id==b.PersonId && x.Active,Ct),400);
            db.StudentEnrollments.Add(new(){StudentId=b.PersonId,CourseOfferingId=b.OfferingId});
        }else{
            Require(await db.Teachers.AnyAsync(x=>x.Id==b.PersonId && x.Active,Ct),400);
            db.TeachingAssignments.Add(new(){TeacherId=b.PersonId,CourseOfferingId=b.OfferingId});
        }
        History(b.Role,$"{b.Role} {b.PersonId} assigned to offering {b.OfferingId}");
        await NotifyPerson(student?b.PersonId:null,student?null:b.PersonId,"Academic",$"New assignment to offering {b.OfferingId}.",student?"enrollments":"assignments",$"{b.PersonId}-{b.OfferingId}");
        return b.OfferingId;
    });

    private async Task TimetableChange(ClassSession s,string change)
    {
        History("Session",$"Class {s.Id} for offering {s.CourseOfferingId} · {change}");
        var message=$"Class {s.Id} · {change}. Check your timetable.";
        await NotifyPerson(null,s.TeacherId,"Academic",message,"sessions",s.Id);
        foreach(var id in await db.Users.Where(u=>u.Active && u.StudentId!=null &&
            db.StudentEnrollments.Any(e=>e.StudentId==u.StudentId && e.CourseOfferingId==s.CourseOfferingId))
            .Select(u=>u.Id).ToListAsync(Ct)) Notify(id,"Academic",message,"sessions",s.Id);
    }

    public sealed record Schedule(long? Id,long OfferingId,long TeacherId,long RoomId,DateTime Start,DateTime End);
    [HttpPost("schedule"),Authorize(Policy=Admin)]
    public Task<Receipt> Plan(Schedule b)=>Commit(AuditAction.AcademicChanged,"Session",async ()=>{
        Require(Utc(b.Start)<Utc(b.End) && b.Start>Now && b.Start<DateTime.MaxValue.AddMinutes(-30),400);
        var o=await db.CourseOfferings.SingleOrDefaultAsync(x=>x.Id==b.OfferingId,Ct)??throw new ApiException(400);
        var term=await db.Terms.SingleOrDefaultAsync(x=>x.Code==o.TermCode,Ct);
        if(term!=null) Require(DateOnly.FromDateTime(b.Start)>=term.Start && DateOnly.FromDateTime(b.End)<=term.End,400);
        Require(await db.TeachingAssignments.AnyAsync(x=>x.TeacherId==b.TeacherId && x.CourseOfferingId==o.Id &&
            db.Teachers.Any(t=>t.Id==x.TeacherId && t.Active),Ct) && await db.Classrooms.AnyAsync(x=>x.Id==b.RoomId,Ct),400);
        Require(!await db.ClassSessions.AnyAsync(s=>s.Id!=b.Id && s.CancelledUtc==null &&
            s.ScheduledStartUtc<b.End && b.Start<s.ScheduledEndUtc &&
            (s.RoomId==b.RoomId || s.TeacherId==b.TeacherId || s.CourseOfferingId==o.Id),Ct));
        var row=b.Id==null ? new ClassSession{CourseOfferingId=o.Id} :
            await db.ClassSessions.SingleOrDefaultAsync(x=>x.Id==b.Id,Ct)??throw new ApiException(404);
        if(b.Id==null)db.ClassSessions.Add(row);
        else {
            Require(row.AttendanceOpensUtc>Now && row.CancelledUtc==null && row.CourseOfferingId==o.Id &&
                !await db.AttendanceAttempts.AnyAsync(a=>a.SessionId==row.Id,Ct) &&
                !await db.AttendanceRecords.AnyAsync(a=>a.SessionId==row.Id,Ct));
            if(row.TeacherId!=b.TeacherId)await NotifyPerson(null,row.TeacherId,"Academic",$"Teacher changed for class {row.Id}.");
        }
        row.TeacherId=b.TeacherId;row.RoomId=b.RoomId;
        row.ScheduledStartUtc=b.Start;row.ScheduledEndUtc=b.End;
        await db.SaveChangesAsync(Ct);
        await TimetableChange(row,b.Id==null?"Scheduled":"Rescheduled");
        return row.Id;
    });

    public sealed record Cancellation(long Id,[Required,StringLength(500)]string Reason);
    [HttpPost("cancel"),Authorize(Policy=TeacherRole)]
    public Task<Receipt> Cancel(Cancellation b)=>Commit(AuditAction.AcademicChanged,"Session",async ()=>{
        var teacher=(await Self()).TeacherId;
        var row=await db.ClassSessions.SingleOrDefaultAsync(x=>x.Id==b.Id && x.TeacherId==teacher,Ct)??throw new ApiException(403);
        Require(row.CancelledUtc==null);
        row.CancelledUtc=Now;
        row.CancellationReason=b.Reason.Trim();
        row.CancelledByTeacherId=teacher;
        await TimetableChange(row,"Cancelled");
        return row.Id;
    });
}
