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
    [HttpPost("decide"),Authorize(Policy=Admin)]
    public Task<Receipt> Decide(Review body)=>Commit(AuditAction.CorrectionDecided,"MarkRequest",async ()=>{
        var item=await db.MarkRequests.SingleOrDefaultAsync(x=>x.Id==body.Id,Ct)??throw new ApiException(404);
        Require(item.Status=="Pending");
        var record=await db.AttendanceRecords.SingleAsync(r=>r.Id==item.RecordId,Ct);
        item.Status=body.Status;
        item.Decision=body.Decision.Trim();
        item.ReviewerId=(await Self()).Id;
        item.DecidedUtc=Now;
        if(item.Status=="Approved"){
            Require(record.Status==item.Original && await db.ClassSessions.AnyAsync(s=>s.Id==record.SessionId &&
                s.TeacherId==item.TeacherId && s.CancelledUtc==null,Ct));
            db.AttendanceCorrections.Add(new(){TeacherId=item.TeacherId,RecordId=record.Id,Reason=item.Reason,
                Previous=record.Status,Current=item.Proposed,ChangedUtc=Now});
            record.Status=item.Proposed;
            audit.Record(AuditAction.AttendanceCorrected,"Attendance",record.Id);
            await NotifyPerson(record.StudentId,null,"Attendance",$"Class {record.SessionId} attendance changed to {record.Status.Label()}.","marks",record.Id);
        }
        await NotifyPerson(null,item.TeacherId,"Attendance",$"Correction #{item.Id} · {item.Status}.","corrections",item.Id);
        return item.Id;
    });

    public sealed record Manual(long SessionId,long StudentId,[Required,RegularExpression("Unavailable|Unsuccessful")]string Verification,
        bool PersonallyVerified,[Required,StringLength(450)]string Reason);

    [HttpPost("manual"),Authorize(Policy=TeacherRole)]
    public Task<Receipt> ManualAttendance(Manual input)=>Commit(AuditAction.ManualVerification,"Attendance",async ()=>{
        var teacher=(await Self()).TeacherId;
        var s=await db.ClassSessions.SingleOrDefaultAsync(x=>x.Id==input.SessionId && x.TeacherId==teacher,Ct)??throw new ApiException(403);
        var now=Now;
        Require(input.PersonallyVerified,400);
        Require(s.CancelledUtc==null && s.AttendanceOpensUtc<=now && now<s.AttendanceClosesUtc);
        Require(await db.Students.AnyAsync(x=>x.Id==input.StudentId && x.Active &&
            db.StudentEnrollments.Any(e=>e.StudentId==x.Id && e.CourseOfferingId==s.CourseOfferingId),Ct),400);
        var attempts=db.AttendanceAttempts.Where(a=>a.StudentId==input.StudentId && a.SessionId==s.Id);
        Require(!await attempts.AnyAsync(a=>a.ExpiresUtc>now && (a.State==AttemptState.Pending || a.State==AttemptState.Processing),Ct));
        if(input.Verification=="Unsuccessful") Require(await attempts.AnyAsync(a=>a.State==AttemptState.Mismatch,Ct));
        var record=new AttendanceRecord{Id=Guid.NewGuid(), StudentId=input.StudentId, SessionId=s.Id,
            VerifiedByTeacherId=teacher,ManualReason=input.Verification+" · "+input.Reason.Trim(), RecordedUtc=now,Status=AttendanceStatus.Present};
        db.AttendanceRecords.Add(record);
        db.AttendanceNotices.Add(new(){RecordId=record.Id,CreatedUtc=now});
        audit.Record(AuditAction.AttendanceRecorded,"Attendance",record.Id);
        audit.Record(AuditAction.NoticeCreated,"Attendance",record.Id);
        await NotifyPerson(record.StudentId,null,"Attendance",$"Teacher verified attendance for class {s.Id}.","marks",record.Id);
        return record.Id;
    });

    public sealed record TimeOff(DateOnly Start,DateOnly End,[Required,StringLength(40)]string Kind,[Required,StringLength(500)]string Reason);

    [HttpPost("apply"),Authorize(Roles=StudentRole+","+TeacherRole)]
    public Task<Receipt> Apply(TimeOff body)=>Commit(AuditAction.LeaveSubmitted,"Leave",async ()=>{
        Require(body.Start!=default && body.Start<=body.End,400);
        var id=(await Self()).Id;
        Require(!await db.LeaveApplications.AnyAsync(x=>x.UserId==id && x.Status!="Rejected" && x.Start<=body.End && x.End>=body.Start,Ct));
        var row=new LeaveApplication{UserId=id,Start=body.Start,End=body.End,Kind=body.Kind.Trim(),Reason=body.Reason.Trim(),SubmittedUtc=Now};
        db.LeaveApplications.Add(row);
        await db.SaveChangesAsync(Ct);
        await NotifyGroup(Admin,"Leave",$"Leave request #{row.Id} awaits review.","leave",row.Id);
        return row.Id;
    });

    [HttpPost("review"),Authorize(Policy=Admin)]
    public Task<Receipt> ReviewLeave(Review body)=>Commit(AuditAction.LeaveDecided,"Leave",async ()=>{
        var row=await db.LeaveApplications.SingleOrDefaultAsync(x=>x.Id==body.Id,Ct)??throw new ApiException(404);
        Require(row.Status=="Pending");
        row.Status=body.Status;
        row.Decision=body.Decision.Trim();
        row.DecidedUtc=Now;
        row.ReviewerId=(await Self()).Id;
        Notify(row.UserId,"Leave",$"Leave request #{row.Id} · {row.Status}.","leave",row.Id);
        return row.Id;
    });
}
