using System.Data;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using UniPass.Api.Contracts;
using UniPass.Api.Data;
using UniPass.Api.Domain;
using UniPass.Api.Middleware;

namespace UniPass.Api.Application;

public sealed class CardService(UniPassDbContext db, DemoPolicy policy, TimeProvider time, AuditLog audit)
{
    // Validate at the service boundary too. A physical UID is never a simulator credential.
    internal static byte[] Identifier(string code)
    {
        if (string.IsNullOrEmpty(code) || !Regex.IsMatch(code, CardInput.DemoCodePattern))
            throw new ApiException(400);
        return Encoding.ASCII.GetBytes(code);
    }

    internal static (string Status, bool EndAssignment) Transition(string current, string requested)
    {
        if (current is not ("Active" or "Suspended" or "Inactive") || current == requested)
            throw new ApiException(409);
        return requested switch
        {
            "Revoked" => ("Retired", true),
            "Released" => ("Inactive", true),
            "Lost" or "Replaced" => (requested, true),
            "Active" or "Suspended" or "Inactive" => (requested, false),
            _ => throw new ApiException(400)
        };
    }

    public async Task<CardInfo> IssueAsync(IssueCard request, CancellationToken ct)
    {
        policy.RequireDemo();
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        if (!await policy.EligibleAsync(request.StudentId, ct)) throw new ApiException(403);
        var identifier = Identifier(request.Code);
        var card = await db.RfidCards.SingleOrDefaultAsync(c => c.Identifier == identifier, ct);
        if (card == null)
        {
            card = new() { Identifier = identifier, Status = "Active" };
            db.RfidCards.Add(card);
            await db.SaveChangesAsync(ct);
            audit.Record(AuditAction.CardRegistered, "Card", card.Id);
        }
        else if (card.Status == "Inactive" && await db.CardAssignments.AnyAsync(x => x.CardId == card.Id && x.EndedUtc != null, ct))
            card.Status = "Active";
        else throw new ApiException(409);
        if (await db.CardAssignments.AnyAsync(x => x.EndedUtc == null &&
            (x.StudentId == request.StudentId || x.CardId == card.Id), ct)) throw new ApiException(409);
        db.CardAssignments.Add(new()
        {
            CardId = card.Id, StudentId = request.StudentId, AssignedUtc = time.GetUtcNow().UtcDateTime
        });
        audit.Record(AuditAction.CardAssigned, "Card", card.Id);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return new(card.Id, card.Status, request.StudentId, DemoPolicy.Mode);
    }

    public async Task<CardInfo> ChangeAsync(long id, ChangeCard input, CancellationToken ct)
    {
        policy.RequireDemo();
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var card = await db.RfidCards.SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw new KeyNotFoundException();
        if (!Regex.IsMatch(Encoding.ASCII.GetString(card.Identifier), CardInput.DemoCodePattern))
            throw new ApiException(403);
        var link = await db.CardAssignments.SingleOrDefaultAsync(x => x.CardId == id && x.EndedUtc == null, ct);
        if (link == null) throw new ApiException(409);
        var change = Transition(card.Status, input.Status);
        if (input.Status == "Active" && !await policy.EligibleAsync(link.StudentId, ct)) throw new ApiException(403);
        card.Status = change.Status;
        if (change.EndAssignment)
            link.EndedUtc = time.GetUtcNow().UtcDateTime;
        audit.Record(input.Status == "Released" ? AuditAction.CardReleased : AuditAction.CardStatusChanged,
            "Card." + card.Status, id);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return new(id, card.Status, link.EndedUtc == null ? link.StudentId : null, DemoPolicy.Mode);
    }
}
