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
    // Count events in the requested window without transmitting private rows to the dashboard.
    [HttpGet("activity/{from}/{to}"), Authorize(Policy=Admin)]
    public async Task<int[]> Activity(DateOnly from,DateOnly to)
    {
        Require(from<=to,400);
        var start=from.ToDateTime(TimeOnly.MinValue);
        var end=to.ToDateTime(TimeOnly.MaxValue);
        var current=Guid.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value);
        var values=await db.Users.Where(u=>u.Id==current)
            .Select(u=>new {
                Sessions=db.ClassSessions.Count(s=>s.ScheduledStartUtc>=start && s.ScheduledStartUtc<=end),
                Marks=db.AttendanceRecords.Count(m=>m.RecordedUtc>=start && m.RecordedUtc<=end),
                Requests=db.LeaveApplications.Count(l=>l.SubmittedUtc>=start && l.SubmittedUtc<=end),
                Visitors=db.Visits.Count(v=>v.RegisteredUtc>=start && v.RegisteredUtc<=end)
            }).SingleAsync(Ct);
        return [values.Sessions,values.Marks,values.Requests,values.Visitors];
    }

    [HttpGet("accounts/{id:guid}/history"), Authorize(Policy=Admin)]
    public async Task<List<Entry>> HistoryForAccount(Guid id)
    {
        if(!await db.Users.AnyAsync(x=>x.Id==id,Ct))throw new ApiException(404);
        var key=id.ToString();
        var events=await db.AuditEvents.Where(x=>x.TargetId==key &&
            (x.Action==AuditAction.AccountCreated || x.Action==AuditAction.RoleAssigned ||
             x.Action==AuditAction.RoleRemoved || x.Action==AuditAction.AccountDeactivated ||
             x.Action==AuditAction.PasswordChanged || x.Action==AuditAction.PasswordRecovered))
            .OrderByDescending(x=>x.OccurredUtc).ThenByDescending(x=>x.Id)
            .Select(x=>new Entry{Id=x.Id.ToString(),Title=x.Action.ToString(),Detail=x.TargetType,Status="Recorded",When=x.OccurredUtc})
            .ToListAsync(Ct);
        foreach(var item in events)item.When=AsUtc(item.When);
        return events;
    }

    [HttpGet("metrics")]
    public async Task<Dictionary<string,int>> Metrics()
    {
        var me=await Self();
        var now=Now;
        var result=new Dictionary<string,int>{
            ["Unread notifications"]=await db.InboxItems.CountAsync(x=>x.UserId==me.Id && x.ReadUtc==null,Ct)
        };
        if(User.IsInRole(Admin)){
            result["Active accounts"]=await db.Users.CountAsync(x=>x.Active,Ct);
            result["Active students"]=await db.Students.CountAsync(x=>x.Active,Ct);
            result["Leave pending"]=await db.LeaveApplications.CountAsync(x=>x.Status=="Pending",Ct);
            result["Corrections pending"]=await db.MarkRequests.CountAsync(x=>x.Status=="Pending",Ct);
            result["Open complaints"]=await db.Complaints.CountAsync(x=>x.Status!="Resolved",Ct);
        }
        if(me.StudentId!=null || me.TeacherId!=null)
            result["My leave pending"]=await db.LeaveApplications.CountAsync(x=>x.UserId==me.Id && x.Status=="Pending",Ct);
        if(me.TeacherId!=null)
            result["My corrections pending"]=await db.MarkRequests.CountAsync(x=>x.TeacherId==me.TeacherId && x.Status=="Pending",Ct);
        if(User.IsInRole(CampusRoles.Librarian) || me.StudentId!=null){
            var loans=db.Loans.Where(x=>x.ReturnedUtc==null && (me.StudentId==null || x.StudentId==me.StudentId));
            if(User.IsInRole(CampusRoles.Librarian)){
                result["Book titles"]=await db.BookTitles.CountAsync(Ct);
                result["Total copies"]=await db.BookCopies.CountAsync(Ct);
                result["Available copies"]=await db.BookCopies.CountAsync(c=>!db.Loans.Any(x=>x.BookCopyId==c.Id && x.ReturnedUtc==null),Ct);
            }
            result["Books on loan"]=await loans.CountAsync(Ct);
            result["Overdue"]=await loans.CountAsync(x=>x.DueUtc<now,Ct);
        }
        if(User.IsInRole(CampusRoles.SecurityStaff)){
            result["Visits completed"]=await db.Visits.CountAsync(x=>x.ExitUtc!=null,Ct);
            result["Visitors inside"]=await db.Visits.CountAsync(x=>x.EntryUtc!=null && x.ExitUtc==null,Ct);
            result["Awaiting entry"]=await db.Visits.CountAsync(x=>x.EntryUtc==null && x.Approved==true && x.UntilUtc>now,Ct);
        }
        return result;
    }
}
