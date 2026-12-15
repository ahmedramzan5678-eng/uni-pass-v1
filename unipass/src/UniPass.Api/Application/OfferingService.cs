using Microsoft.EntityFrameworkCore;
using UniPass.Api.Contracts;
using UniPass.Api.Data;

namespace UniPass.Api.Application;

public sealed class OfferingService(UniPassDbContext db)
{
    public Task<List<OfferingResponse>> ListAsync(OfferingQuery query, CancellationToken ct) =>
        db.CourseOfferings.AsNoTracking().Where(x => x.TermCode == query.Term)
            .OrderBy(x => x.CourseCode).ThenBy(x => x.SectionCode).Take(query.Limit)
            .Select(x => new OfferingResponse(x.Id, x.CourseCode, x.SectionCode, x.TermCode))
            .ToListAsync(ct);
}
