using System.Data;
using System.Text;
using Microsoft.EntityFrameworkCore;
using UniPass.Api.Contracts;
using UniPass.Api.Data;
using UniPass.Api.Domain;
using UniPass.Api.Middleware;

namespace UniPass.Api.Application;

public sealed class CardService(UniPassDbContext db, DemoPolicy policy, TimeProvider time, AuditLog audit)
{
    internal static byte[] Identifier(string code) => Encoding.ASCII.GetBytes(code);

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
        if (!Encoding.ASCII.GetString(card.Identifier).StartsWith("DEMO-", StringComparison.Ordinal))
            throw new ApiException(403);
        var link = await db.CardAssignments.SingleOrDefaultAsync(x => x.CardId == id && x.EndedUtc == null, ct);
        if (link == null || card.Status is "Replaced" or "Lost" or "Retired" || card.Status == input.Status)
            throw new ApiException(409);
        if (input.Status == "Active" && !await policy.EligibleAsync(link.StudentId, ct)) throw new ApiException(403);
        card.Status = input.Status switch { "Revoked" => "Retired", "Released" => "Inactive", _ => input.Status };
        if (input.Status is "Lost" or "Revoked" or "Released" or "Replaced")
            link.EndedUtc = time.GetUtcNow().UtcDateTime;
        audit.Record(input.Status == "Released" ? AuditAction.CardReleased : AuditAction.CardStatusChanged,
            "Card." + card.Status, id);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return new(id, card.Status, link.EndedUtc == null ? link.StudentId : null, DemoPolicy.Mode);
    }
}
