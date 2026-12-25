using CvIa.Domain.Cv;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Cv.Persistence;

/// <summary>UC-093 : données partagées entre les candidats, sans <c>user_id</c> (exception de docs/domains.md).</summary>
internal sealed class EfJobChoicesRepository(CvIaDbContext db, TimeProvider clock) : IJobChoicesRepository
{
    public Task<JobChoices?> Find(JobChoicesSubject subject, CancellationToken cancellationToken)
    {
        var oldest = clock.GetUtcNow() - JobChoicesRules.KeptFor;
        return db.OccupationSuggestions.AsNoTracking()
            .Where(s => s.CountryCode == subject.CountryCode && s.Language == subject.Language && s.TitleKey == subject.Key && s.CreatedAt > oldest)
            .Select(s => new JobChoices(s.Tasks, s.Skills, s.Degrees))
            .SingleOrDefaultAsync(cancellationToken);
    }

    // ON CONFLICT : deux candidats du même métier au même instant ne doivent pas faire échouer le second.
    public async Task Keep(JobChoicesSubject subject, JobChoices choices, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var oldest = now - JobChoicesRules.KeptFor;
        await db.Database.ExecuteSqlAsync($"DELETE FROM occupation_suggestions WHERE created_at <= {oldest}", cancellationToken);
        await db.Database.ExecuteSqlAsync($"""
            INSERT INTO occupation_suggestions (country_code, language, title_key, tasks, skills, degrees, created_at)
            VALUES ({subject.CountryCode}, {subject.Language}, {subject.Key}, {choices.Tasks.ToArray()}, {choices.Skills.ToArray()}, {choices.Degrees.ToArray()}, {now})
            ON CONFLICT (country_code, language, title_key) DO UPDATE
            SET tasks = excluded.tasks, skills = excluded.skills, degrees = excluded.degrees, created_at = excluded.created_at
            """, cancellationToken);
    }
}