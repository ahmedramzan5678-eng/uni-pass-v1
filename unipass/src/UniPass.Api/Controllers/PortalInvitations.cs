using System.Security.Cryptography;
using System.Text;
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
    public sealed record Invite([Required,EmailAddress,StringLength(254)]string Email,[Required,OfficialRole]string Role,
        [StringLength(48),RegularExpression(@"^[A-Za-z0-9][A-Za-z0-9._/-]*$")]string? InstitutionalId);
    public sealed record Manage(Guid Id,[Required,RegularExpression("Resend|Revoke")]string Operation);
    private static byte[] Hash(string value)=>SHA256.HashData(Encoding.UTF8.GetBytes(value));
    private async Task Prepare(Invitation i,IInvitationDelivery delivery)
    {
        Require(!await db.Users.AnyAsync(u=>u.NormalizedEmail==i.Email.ToUpper(),Ct));
        Require((i.Role is StudentRole or TeacherRole)==!string.IsNullOrWhiteSpace(i.InstitutionalId),400);
        if(i.Role==StudentRole) Require(await db.Students.AnyAsync(s=>s.Active && s.InstitutionalId==i.InstitutionalId &&
            !db.Users.Any(u=>u.StudentId==s.Id),Ct),400);
        else if(i.Role==TeacherRole) Require(await db.Teachers.AnyAsync(s=>s.Active && s.InstitutionalId==i.InstitutionalId &&
            !db.Users.Any(u=>u.TeacherId==s.Id),Ct),400);
        else Require(i.InstitutionalId==null,400);
        var token=Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        i.Digest=Hash(token);
        i.ExpiresUtc=Now.AddHours(24);
        delivery.Queue(i,token);
    }
    [HttpPost("invite"),Authorize(Policy=Admin),EnableRateLimiting("Sensitive")]
    public Task<Receipt> Issue(Invite body,[FromServices]IInvitationDelivery delivery) =>
        Commit(AuditAction.InvitationCreated,"Invitation",async ()=>{
            var i=new Invitation {Email=body.Email.Trim(),Role=body.Role,InstitutionalId=body.InstitutionalId,Digest=[]};
            await Prepare(i,delivery);
            db.Invitations.Add(i);
            return i.Id;
        });

    [HttpPost("manage"),Authorize(Policy=Admin),EnableRateLimiting("Sensitive")]
    public Task<Receipt> ManageInvitation(Manage body,[FromServices]IInvitationDelivery delivery) =>
        Commit(body.Operation=="Revoke"?AuditAction.InvitationRevoked:AuditAction.InvitationResent,"Invitation",async ()=>{
            var i=await db.Invitations.SingleOrDefaultAsync(x=>x.Id==body.Id,Ct)??throw new ApiException(404);
            Require(i.Status=="Pending");
            if(body.Operation=="Revoke"){i.Status="Revoked"; MailOutbox.Finish(i, "Cancelled");}
            else await Prepare(i,delivery);
            return i.Id;
        });

    [HttpPost("activate"),AllowAnonymous,EnableRateLimiting("Sensitive")]
    public async Task Activate(RecoveryRequest body)
    {
        Require(User.Identity?.IsAuthenticated!=true);
        await Commit(AuditAction.InvitationRedeemed,"Invitation",async ()=>{
            var i=await db.Invitations.SingleOrDefaultAsync(x=>x.Email==body.Email && x.Status=="Pending",Ct);
            if(i==null || i.ExpiresUtc<=Now || !CryptographicOperations.FixedTimeEquals(i.Digest,Hash(body.Token)))
                throw new ApiException(400);
            var created=await accounts.CreateAsync(new ProvisionRequest{Email=i.Email,Role=i.Role,
                InstitutionalId=i.InstitutionalId,Password=body.Password},Ct);
            i.Status="Used";
            MailOutbox.Finish(i, "Redeemed");
            Notify(created.Id,"Account","Invitation accepted. Your university account is active.");
            return i.Id;
        });
    }
}
