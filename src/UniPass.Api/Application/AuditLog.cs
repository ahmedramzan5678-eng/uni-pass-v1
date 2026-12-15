using System.Security.Claims;
using UniPass.Api.Data;
using UniPass.Api.Domain;

namespace UniPass.Api.Application;

// Stage events on the caller's DbContext so the operation and evidence commit together.
public sealed class AuditLog(UniPassDbContext db, IHttpContextAccessor request, TimeProvider time)
{
    public void Record(AuditAction action, string targetType, object targetId, Guid? authenticatedActor = null)
    {
        var http = request.HttpContext;
        var actor = authenticatedActor;
        if (actor is null && http?.User.Identity?.IsAuthenticated == true &&
            Guid.TryParse(http.User.FindFirstValue(ClaimTypes.NameIdentifier), out var id))
            actor = id;

        db.AuditEvents.Add(new AuditEvent
        {
            ActorId = actor,
            Action = action,
            TargetType = targetType,
            TargetId = targetId.ToString()!,
            OccurredUtc = time.GetUtcNow().UtcDateTime,
            CorrelationId = http?.TraceIdentifier ?? Guid.NewGuid().ToString("N")
        });
    }
}
