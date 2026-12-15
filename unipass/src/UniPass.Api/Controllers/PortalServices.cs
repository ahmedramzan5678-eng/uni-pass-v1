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

    public sealed record Book([Required,StringLength(180)]string Title,[Required,StringLength(120)]string Author);
    public sealed record Copy(long BookId,[Required,StringLength(48)]string Barcode);
    public sealed record Borrow([Required,StringLength(48)]string Barcode,[Required,StringLength(48)]string InstitutionalId,DateTime Due);
    [HttpPost("book"),Authorize(Policy=CampusRoles.Librarian)]
    public Task<Receipt> RegisterBook(Book b)=>Commit(AuditAction.BookRegistered,"Book",async ()=>{
        var title=db.BookTitles.Add(new(){Title=b.Title.Trim(),Author=b.Author.Trim()}).Entity;
        await db.SaveChangesAsync(Ct);
        return title.Id;
    });
    [HttpPost("copy"),Authorize(Policy=CampusRoles.Librarian)]
    public Task<Receipt> RegisterCopy(Copy b)=>Commit(AuditAction.CopyRegistered,"Copy",async ()=>{
        Require(await db.BookTitles.AnyAsync(x=>x.Id==b.BookId,Ct),400);
        var copy=db.BookCopies.Add(new(){BookTitleId=b.BookId,Barcode=b.Barcode.Trim()}).Entity;
        await db.SaveChangesAsync(Ct);
        return copy.Id;
    });
    [HttpPost("lend"),Authorize(Policy=CampusRoles.Librarian)]
    public Task<Receipt> Lend(Borrow b)=>Commit(AuditAction.LoanIssued,"Loan",async ()=>{
        var now=Now;
        Require(Utc(b.Due)>now,400);
        var student=await db.Students.SingleOrDefaultAsync(x=>x.InstitutionalId==b.InstitutionalId && x.Active &&
            db.Users.Any(u=>u.Active && u.StudentId==x.Id),Ct)??throw new ApiException(400);
        var copy=await db.BookCopies.SingleOrDefaultAsync(x=>x.Barcode==b.Barcode,Ct)??throw new ApiException(404);
        Require(!await db.Loans.AnyAsync(l=>l.BookCopyId==copy.Id && l.ReturnedUtc==null,Ct));
        var loan=db.Loans.Add(new(){BookCopyId=copy.Id,StudentId=student.Id,IssuedUtc=now,DueUtc=b.Due}).Entity;
        await db.SaveChangesAsync(Ct);
        await NotifyPerson(student.Id,null,"Library",$"Loan #{loan.Id} issued. Due {loan.DueUtc:u}.","loans",loan.Id);
        return loan.Id;
    });
    [HttpPost("return"),Authorize(Policy=CampusRoles.Librarian)]
    public Task<Receipt> Return(Key b)=>Commit(AuditAction.LoanReturned,"Loan",async ()=>{
        var row=await db.Loans.SingleOrDefaultAsync(x=>x.Id==b.Id,Ct)??throw new ApiException(404);
        Require(row.ReturnedUtc==null);
        row.ReturnedUtc=Now;
        await NotifyPerson(row.StudentId,null,"Library",$"Loan #{row.Id} returned.","loans",row.Id);
        return row.Id;
    });

    public sealed record Guest([Required,StringLength(100)]string Visitor,[Required,StringLength(100)]string Host,
        [Required,StringLength(240)]string Purpose,DateTime Until);
    [HttpPost("visit"),Authorize(Policy=CampusRoles.SecurityStaff)]
    public Task<Receipt> RegisterVisit(Guest body)=>Commit(AuditAction.VisitRegistered,"Visit",async ()=>{
        var now=Now;
        Require(Utc(body.Until)>now,400);
        var row=db.Visits.Add(new(){Visitor=body.Visitor.Trim(),Host=body.Host.Trim(),Purpose=body.Purpose.Trim(),
            RegisteredUtc=now,UntilUtc=body.Until}).Entity;
        await db.SaveChangesAsync(Ct);
        return row.Id;
    });

    [HttpPost("authorize-visit"),Authorize(Policy=Admin)]
    public Task<Receipt> AuthorizeVisit(Review input)=>Commit(AuditAction.VisitReviewed,"Visit",async ()=>{
        var row=await db.Visits.SingleOrDefaultAsync(x=>x.Id==input.Id,Ct)??throw new ApiException(404);
        Require(row.Approved==null && row.EntryUtc==null && row.UntilUtc>Now);
        row.Approved=input.Status=="Approved";
        row.ReviewerId=(await Self()).Id;
        row.ReviewReason=input.Decision.Trim();
        row.ReviewedUtc=Now;
        await NotifyGroup(CampusRoles.SecurityStaff,"Visitors",$"Visit #{row.Id} · {input.Status}.","visits",row.Id);
        return row.Id;
    });

    [HttpPost("enter"),Authorize(Policy=CampusRoles.SecurityStaff)]
    public Task<Receipt> Enter(Key b)=>Move(b.Id,true);
    [HttpPost("exit"),Authorize(Policy=CampusRoles.SecurityStaff)]
    public Task<Receipt> ExitVisit(Key b)=>Move(b.Id,false);
    private Task<Receipt> Move(long id,bool enter)=>Commit(enter?AuditAction.VisitEntered:AuditAction.VisitExited,"Visit",async ()=>{
        var row=await db.Visits.SingleOrDefaultAsync(x=>x.Id==id,Ct)??throw new ApiException(404);
        var now=Now;
        Require(row.ExitUtc==null);
        if(enter){
            Require(row.Approved==true && row.EntryUtc==null && row.UntilUtc>now);
            row.EntryUtc=now;
        }else{
            Require(row.EntryUtc!=null);
            row.ExitUtc=now;
        }
        return id;
    });

    public sealed record Case([Required,StringLength(120)]string Subject,[Required,StringLength(1600)]string Details, [Required,RegularExpression("Academic|Attendance|Library|Campus Services|Other")]string Category);
    [HttpPost("file"),Authorize(Policy=StudentRole)]
    public Task<Receipt> FileComplaint(Case b)=>Commit(AuditAction.ComplaintFiled,"Complaint",async ()=>{
        var row=db.Complaints.Add(new(){UserId=(await Self()).Id,Category=b.Category,Subject=b.Subject.Trim(),Details=b.Details.Trim(),SubmittedUtc=Now}).Entity;
        await db.SaveChangesAsync(Ct);
        await NotifyGroup(Admin,"Complaints",$"Complaint #{row.Id} awaits review.","cases",row.Id);
        return row.Id;
    });
    public sealed record Answer(long Id,[Required,StringLength(1200)]string Message,bool Resolve);
    [HttpPost("answer"),Authorize(Policy=Admin)]
    public Task<Receipt> Respond(Answer b)=>Commit(AuditAction.ComplaintAnswered,"Complaint",async ()=>{
        var row=await db.Complaints.SingleOrDefaultAsync(x=>x.Id==b.Id,Ct)??throw new ApiException(404);
        Require(row.Status!="Resolved");
        row.Status=b.Resolve?"Resolved":"Responded";
        db.CaseReplies.Add(new(){ComplaintId=row.Id,ActorId=(await Self()).Id,Message=b.Message.Trim(),SentUtc=Now,Resolved=b.Resolve});
        Notify(row.UserId,"Complaints",$"Complaint #{row.Id} · {row.Status}.","cases",row.Id);
        return row.Id;
    });

    [HttpPost("read")]
    public Task<Receipt> ReadNotice(Key b)=>Commit(AuditAction.NotificationRead,"Notification",async ()=>{
        var user=(await Self()).Id;
        var row=await db.InboxItems.SingleOrDefaultAsync(x=>x.Id==b.Id && x.UserId==user,Ct)??throw new ApiException(404);
        Require(row.ReadUtc==null);
        row.ReadUtc=Now;
        return row.Id;
    });

    public sealed record Broadcast([Required,OfficialRole]string Role,[Required,StringLength(400)]string Message);
    [HttpPost("broadcast"),Authorize(Policy=Admin)]
    public Task<Receipt> Announce(Broadcast b)=>Commit(AuditAction.AnnouncementSent,"Announcement",async ()=>{
        await NotifyGroup(b.Role,"Announcement",b.Message.Trim());
        Require(db.ChangeTracker.Entries<InboxItem>().Any());
        return b.Role;
    });
}
