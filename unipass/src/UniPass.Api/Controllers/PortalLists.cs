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
    public sealed class Entry
    {
        public required string Id {get;init;}
        public required string Title {get;init;}
        public required string Detail {get;init;}
        public required string Status {get;init;}
        public DateTime? When {get;set;}
        public DateTime? Until {get;set;}
        public DateTime? Completed {get;set;}
        public string? Course {get;init;}
        public string? RelatedArea {get;init;}
        public string? RelatedId {get;init;}
        public string? Category {get;init;}
        public string? Term {get;init;}
    }
    public sealed record Records(List<Entry> Rows,int Total,int Page,bool Snapshot=false);
    public sealed class Filter
    {
        [RegularExpression("[a-zA-Z0-9-]{1,64}")] public string? Ref {get;set;}
        [RegularExpression("Academic|Attendance|Library|Campus Services|Other")] public string? Category {get;set;}
        [StringLength(100)] public string? Q {get;set;}
        [StringLength(48)] public string? Status {get;set;}
        [StringLength(32)] public string? Term {get;set;}
        [StringLength(32)] public string? Course {get;set;}
        public DateOnly? From {get;set;}
        public DateOnly? To {get;set;}
        public bool Snapshot {get;set;}
        [Range(1,1000000)] public int Page {get;set;}=1;
        [RegularExpression("new|old|title")] public string? Sort {get;set;}
    }

    [HttpGet("list/{area}")]
    public async Task<Records> List(string area,[FromQuery] Filter f)
    {
        var u=await Self();
        var stable = BuildList(db, User, u, Now, area, f);
        int total;
        List<Entry> rows;
        if (f.Snapshot)
        {
            // One bounded read. Release locks before JSON serialization and file generation.
            await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, Ct);
            rows = await stable.Take(ExportLimit + 1).ToListAsync(Ct);
            Require(rows.Count <= ExportLimit, 413);
            total = rows.Count;
            await tx.CommitAsync(Ct);
        }
        else
        {
            total = await stable.CountAsync(Ct);
            rows = await stable.Skip((f.Page - 1) * 20).Take(20).ToListAsync(Ct);
        }
        foreach(var x in rows){
            x.When=AsUtc(x.When); x.Until=AsUtc(x.Until); x.Completed=AsUtc(x.Completed);
        }
        return new(rows,total,f.Page,f.Snapshot);
    }

    internal static IOrderedQueryable<Entry> BuildList(UniPassDbContext db,
        System.Security.Claims.ClaimsPrincipal principal, Account u, DateTime now, string area, Filter f)
    {
        var admin=principal.IsInRole(Admin);
        var teacher=principal.IsInRole(TeacherRole);
        var student=principal.IsInRole(StudentRole);
        var library=principal.IsInRole(CampusRoles.Librarian);
        var security=principal.IsInRole(CampusRoles.SecurityStaff);
        if (f.Snapshot)
        {
            Require(f.Page == 1, 400);
            Require(CanExport(area, admin, library), 403);
        }
        IQueryable<Entry> query=area switch{
            "users" when admin=>from x in db.Users join ur in db.UserRoles on x.Id equals ur.UserId
                join r in db.Roles on ur.RoleId equals r.Id select new Entry{Id=x.Id.ToString(),Title=x.Email!,
                Detail=r.Name!+(x.StudentId!=null?" · Student "+x.StudentId.ToString():x.TeacherId!=null?" · Teacher "+x.TeacherId.ToString():""),
                Status=x.Active?"Active":"Inactive",When=x.CreatedUtc},
            "invitations" when admin=>db.Invitations.Select(x=>new Entry{Id=x.Id.ToString(),Title=x.Email,
                Detail=x.Role+" "+(x.InstitutionalId??"")+
                    (x.DeliveryState==null?"":" · Delivery: "+x.DeliveryState)+
                    (x.DeliveryAttempts>0?" · Attempts: "+x.DeliveryAttempts.ToString():""),Status=x.Status=="Pending" && x.ExpiresUtc<=now?"Expired":x.Status,When=x.ExpiresUtc}),
            "students" when admin || teacher =>db.Students.Where(x=>admin ||
                db.StudentEnrollments.Any(e=>e.StudentId==x.Id && db.TeachingAssignments.Any(a=>a.TeacherId==u.TeacherId && a.CourseOfferingId==e.CourseOfferingId)))
                .Select(x=>new Entry{Id=x.Id.ToString(),Title=x.DisplayName,Detail=x.InstitutionalId+(x.ProgramId==null?"":" · Program "+x.ProgramId.ToString())+
                (admin && db.Users.Any(a=>a.StudentId==x.Id)?" · Linked":""), Status=x.Active?"Active":"Inactive"}),
            "teachers" when admin=>db.Teachers.Select(x=>new Entry{Id=x.Id.ToString(),Title=x.DisplayName,
                Detail=x.InstitutionalId+" "+(x.Designation??"")+(x.DepartmentId==null?"":" · Department "+x.DepartmentId.ToString())+
                (db.Users.Any(a=>a.TeacherId==x.Id)?" · Linked":""),Status=x.Active?"Active":"Inactive"}),
            "departments" when admin=>db.Departments.Select(x=>new Entry{Id=x.Id.ToString(),Title=x.Name,Detail="Academic unit",Status="Department"}),
            "programs" when admin=>from x in db.StudyPrograms join d in db.Departments on x.DepartmentId equals d.Id
                select new Entry{Id=x.Id.ToString(),Title=x.Name,Detail=d.Name,Status="Program"},
            "courses" when admin=>db.Courses.Select(x=>new Entry{Id=x.Code,Title=x.Name,Detail=x.Code,Status="Course"}),
            "rooms" when admin=>db.Classrooms.Select(x=>new Entry{Id=x.Id.ToString(),Title=x.Name,Detail="Classroom",Status="Room"}),
            "terms" when admin=>db.Terms.Select(x=>new Entry{Id=x.Code,Title=x.Code,Detail=x.Start.ToString()+" – "+x.End.ToString(),Status="Term"}),
            "offerings" when admin=>db.CourseOfferings.Select(x=>new Entry{Id=x.Id.ToString(),Title=x.CourseCode,
                Detail=x.TermCode+" · Section "+x.SectionCode,Status="Offering",Term=x.TermCode,Course=x.CourseCode}),
            "enrollments" when admin || (student && f.Ref!=null)=>from e in db.StudentEnrollments join x in db.Students on e.StudentId equals x.Id
                join o in db.CourseOfferings on e.CourseOfferingId equals o.Id where admin || x.Id==u.StudentId select new Entry{Id=x.Id.ToString()+"-"+o.Id.ToString(),
                Title=x.DisplayName,Detail=x.InstitutionalId+" · Offering "+o.Id.ToString(),Term=o.TermCode,Course=o.CourseCode,Status="Enrolled"},
            "assignments" when admin || (teacher && f.Ref!=null)=>from a in db.TeachingAssignments join x in db.Teachers on a.TeacherId equals x.Id
                join o in db.CourseOfferings on a.CourseOfferingId equals o.Id where admin || x.Id==u.TeacherId select new Entry{Id=x.Id.ToString()+"-"+o.Id.ToString(),
                Title=x.DisplayName,Detail=x.InstitutionalId+" · Offering "+o.Id.ToString(),Term=o.TermCode,Course=o.CourseCode,Status="Assigned"},
            "history" when admin=>db.AcademicChanges.Select(x=>new Entry{Id=x.Id.ToString(),Title=x.Kind,Detail=x.Description,Status="Recorded",When=x.OccurredUtc}),
            "sessions" when admin || student || teacher=>from s in db.ClassSessions join o in db.CourseOfferings on s.CourseOfferingId equals o.Id
                where admin || (teacher && s.TeacherId==u.TeacherId) || (student && db.StudentEnrollments.Any(e=>e.StudentId==u.StudentId && e.CourseOfferingId==o.Id))
                select new Entry{Id=s.Id.ToString(),Title=o.CourseCode+" · "+o.SectionCode,Term=o.TermCode,Course=o.CourseCode,
                Detail="Offering "+o.Id.ToString()+" · Teacher "+s.TeacherId.ToString()+" · Room "+
                (db.Classrooms.Where(r=>r.Id==s.RoomId).Select(r=>r.Name).FirstOrDefault()??"unassigned"),
                When=s.ScheduledStartUtc,Until=s.ScheduledEndUtc,Status=s.CancelledUtc!=null?"Cancelled":s.ScheduledEndUtc<=now?"Ended":"Scheduled"},
            "effective" when admin || student || teacher =>
                from s in db.ClassSessions
                join o in db.CourseOfferings on s.CourseOfferingId equals o.Id
                join e in db.StudentEnrollments on o.Id equals e.CourseOfferingId
                where admin || (student && e.StudentId==u.StudentId) || (teacher && s.TeacherId==u.TeacherId)
                join mark in db.AttendanceRecords on new {e.StudentId,SessionId=s.Id} equals new {mark.StudentId,mark.SessionId} into matches
                from m in matches.DefaultIfEmpty()
                let day=DateOnly.FromDateTime(s.ScheduledStartUtc)
                let excused=db.LeaveApplications.Any(l=>l.Status=="Approved" && l.Start<=day && l.End>=day &&
                    db.Users.Any(owner=>owner.Id==l.UserId && owner.StudentId==e.StudentId))
                select new Entry{Id=s.Id.ToString()+"-"+e.StudentId.ToString(),Title="Student "+e.StudentId.ToString()+" · Session "+s.Id.ToString(),
                    When=s.ScheduledStartUtc,Course=o.CourseCode,Term=o.TermCode,Detail="Offering "+o.Id.ToString(),
                    Status=s.CancelledUtc!=null?"Cancelled":excused && (m==null || m.Status==AttendanceStatus.Absent)?"On Leave":
                    m==null?"No mark":m.Status==AttendanceStatus.OnLeave?"On Leave":m.Status==AttendanceStatus.PendingReview?"Pending Review":m.Status.ToString()},
            "marks" when admin || student || teacher=>from m in db.AttendanceRecords join s in db.ClassSessions on m.SessionId equals s.Id
                join o in db.CourseOfferings on s.CourseOfferingId equals o.Id
                where admin || (student && m.StudentId==u.StudentId) || (teacher && s.TeacherId==u.TeacherId)
                select new Entry{Id=m.Id.ToString(),Title="Student "+m.StudentId.ToString()+" · Session "+s.Id.ToString(),When=m.RecordedUtc,
                    Course=o.CourseCode,Term=o.TermCode,Detail=s.CancelledUtc!=null?"Class cancelled":m.AttemptId==null?"Teacher verified":"Station",
                    Status=m.Status==AttendanceStatus.OnLeave?"On Leave":m.Status==AttendanceStatus.PendingReview?"Pending Review":m.Status.ToString()},
            "corrections" when admin || teacher=>from x in db.MarkRequests join m in db.AttendanceRecords on x.RecordId equals m.Id
                where admin || x.TeacherId==u.TeacherId select new Entry{Id=x.Id.ToString(),Title="Session "+m.SessionId.ToString()+
                " · Student "+m.StudentId.ToString()+" · "+x.Original.ToString()+" → "+x.Proposed.ToString(),
                Detail="Teacher "+x.TeacherId.ToString()+" · "+x.Reason+" · "+(x.Decision??"Awaiting review"),Status=x.Status,When=x.RequestedUtc,Completed=x.DecidedUtc},
            "reviews" when admin || teacher=>from a in db.AttendanceAttempts join s in db.ClassSessions on a.SessionId equals s.Id
                where (admin || s.TeacherId==u.TeacherId) && a.State==AttemptState.Mismatch &&
                !db.AttendanceRecords.Any(r=>r.SessionId==s.Id && r.StudentId==a.StudentId)
                group a by new {a.SessionId,a.StudentId} into g where g.Count()>=5 select new Entry{
                Id=g.Key.SessionId.ToString()+"-"+g.Key.StudentId.ToString(), Title="Student "+g.Key.StudentId.ToString(),
                Detail="Session "+g.Key.SessionId.ToString(),Status="Pending Review",When=g.Max(m=>m.StartedUtc)},
            "cards" when admin=>from a in db.CardAssignments join c in db.RfidCards on a.CardId equals c.Id
                select new Entry{Id=a.Id.ToString(),Title="Card "+c.Id.ToString(),Detail="Student "+a.StudentId.ToString(),
                When=a.AssignedUtc,Completed=a.EndedUtc,Status=a.EndedUtc==null?c.Status:"Released"},
            "references" when admin=>db.FaceReferences.Select(x=>new Entry{Id=x.StudentId.ToString(),Title="Student "+x.StudentId.ToString(),
                Detail="Consent recorded",When=x.ConsentUtc,Status="Enrolled"}),
            "devices" when admin=>db.TrustedDevices.Select(x=>new Entry{Id=x.Id.ToString(),Title=x.Name,Detail=x.Type.ToString(),When=x.RegisteredUtc,
                Completed=x.LastSeenUtc,Status=x.RevokedUtc==null?"Registered":"Revoked"}),
            "leave" when admin || student || teacher=>from x in db.LeaveApplications join a in db.Users on x.UserId equals a.Id
                where admin || x.UserId==u.Id select new Entry{Id=x.Id.ToString(),Title=a.Email+" · "+x.Kind,
                Detail=x.Start.ToString()+" – "+x.End.ToString()+" · "+x.Reason+" · "+(x.Decision??"Awaiting review"),When=x.SubmittedUtc,Completed=x.DecidedUtc,Status=x.Status},
            "books" when admin || library || student=>db.BookTitles.Select(x=>new Entry{Id=x.Id.ToString(),Title=x.Title,Detail=x.Author,
                Status=db.BookCopies.Any(c=>c.BookTitleId==x.Id && !db.Loans.Any(l=>l.BookCopyId==c.Id && l.ReturnedUtc==null))?"Available":"Unavailable"}),
            "copies" when admin || library=>from c in db.BookCopies join b in db.BookTitles on c.BookTitleId equals b.Id
                select new Entry{Id=c.Id.ToString(),Title=b.Title,Detail=c.Barcode,Status=db.Loans.Any(l=>l.BookCopyId==c.Id && l.ReturnedUtc==null)?"On loan":"Available"},
            "loans" when admin || library || student=>from l in db.Loans join c in db.BookCopies on l.BookCopyId equals c.Id
                join b in db.BookTitles on c.BookTitleId equals b.Id join x in db.Students on l.StudentId equals x.Id
                where admin || library || x.Id==u.StudentId select new Entry{Id=l.Id.ToString(),Title=b.Title,Detail=c.Barcode+" · "+x.InstitutionalId,
                Status=l.ReturnedUtc!=null?"Returned":l.DueUtc<now?"Overdue":"On loan",When=l.IssuedUtc,Until=l.DueUtc,Completed=l.ReturnedUtc},
            "visits" when admin || security=>db.Visits.Select(x=>new Entry{Id=x.Id.ToString(),Title=x.Visitor,Detail=x.Host+" · "+x.Purpose+" · "+(x.ReviewReason??"Awaiting approval")+
                (x.EntryUtc==null?"":" · Entered "+x.EntryUtc.ToString()+" UTC"),When=x.RegisteredUtc,Until=x.UntilUtc,Completed=x.ExitUtc,
                Status=x.ExitUtc!=null?"Exited":x.EntryUtc!=null?"Inside":x.Approved==false?"Rejected":x.UntilUtc<=now?"Expired":x.Approved==true?"Approved":"Pending"}),
            "cases" when student || admin=>db.Complaints.Where(x=>admin || x.UserId==u.Id).Select(x=>new Entry{
                Id=x.Id.ToString(),Category=x.Category,Title=x.Subject,Detail=x.Details,Status=x.Status,When=x.SubmittedUtc}),
            "replies" when student || admin=>from r in db.CaseReplies join c in db.Complaints on r.ComplaintId equals c.Id
                where admin || c.UserId==u.Id select new Entry{Id=r.Id.ToString(),Title="Complaint "+c.Id.ToString()+" · "+c.Subject,
                    Detail=r.Message,Status=r.Resolved?"Resolved":"Responded",When=r.SentUtc},
            "notifications"=>db.InboxItems.Where(x=>x.UserId==u.Id).Select(x=>new Entry{Id=x.Id.ToString(),Title=x.Topic,Detail=x.Message,RelatedArea=x.RelatedArea,RelatedId=x.RelatedId,
                    When=x.CreatedUtc,Completed=x.ReadUtc,Status=x.ReadUtc==null?"Unread":"Read"}),
            "audit" when admin=>db.AuditEvents.Select(x=>new Entry{Id=x.Id.ToString(),Title=x.Action.ToString(),Detail="Actor "+
                (x.ActorId==null?"system or anonymous":x.ActorId.ToString())+" · "+x.TargetType+" "+x.TargetId,Status=x.TargetType,When=x.OccurredUtc}),
            _=>throw new ApiException(403)
        };
        if(f.Ref is { } reference) query=query.Where(x=>x.Id==reference);
        if(f.Category is { } category){
            Require(area=="cases",400);
            query=query.Where(x=>x.Category==category);
        }
        if(f.Q is { } q) query=query.Where(x=>x.Title.Contains(q) || x.Detail.Contains(q) || x.Id==q);
        if(f.Status is { } status) query=query.Where(x=>x.Status==status);
        if(f.Term!=null || f.Course!=null){
            Require(area is "sessions" or "effective" or "marks" or "offerings" or "assignments" or "enrollments",400);
            if(f.Term!=null)query=query.Where(x=>x.Term==f.Term);
            if(f.Course!=null)query=query.Where(x=>x.Course==f.Course);
        }
        var dated=area is not ("students" or "teachers" or "departments" or "programs" or "rooms" or "terms" or "courses" or "offerings" or "enrollments" or "assignments" or "books" or "copies");
        if(f.From!=null || f.To!=null){
            Require(dated && !(f.From>f.To),400);
            if(f.From is {} from){var start=from.ToDateTime(TimeOnly.MinValue);query=query.Where(x=>x.When>=start);}
            if(f.To is {} to){var end=to.ToDateTime(TimeOnly.MaxValue);query=query.Where(x=>x.When<=end);}
        }
        var ordered=!dated || f.Sort=="title"?query.OrderBy(x=>x.Title):f.Sort=="old"?query.OrderBy(x=>x.When):query.OrderByDescending(x=>x.When);
        return ordered.ThenBy(x => x.Id);
    }

    private const int ExportLimit = 2000;
    private static bool CanExport(string area, bool admin, bool library) =>
        (library && area is "books" or "copies") ||
        (admin && area is "marks" or "effective" or "sessions" or "students" or "teachers"
            or "offerings" or "enrollments" or "assignments" or "leave" or "loans" or "books"
            or "visits" or "cases" or "users" or "audit");

    private static DateTime? AsUtc(DateTime? value)=>value==null?null:DateTime.SpecifyKind(value.Value,DateTimeKind.Utc);
}
