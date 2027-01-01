using CvIa.Domain.Ai;
using CvIa.Infrastructure.Shared.Outbox;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CvIa.Infrastructure.Ai.Persistence;

/// <summary>UC-084 : la version choisie d'une famille de consignes.</summary>
internal sealed class ActivePromptVersionRecord
{
    public string Prompt { get; set; } = "";
    public string ActiveVersion { get; set; } = "";
    public DateTimeOffset ActivatedAt { get; set; }
    public int Version { get; set; }
}

internal sealed class ActivePromptVersionRecordConfiguration : IEntityTypeConfiguration<ActivePromptVersionRecord>
{
    public void Configure(EntityTypeBuilder<ActivePromptVersionRecord> builder)
    {
        builder.ToTable("active_prompt_versions");
        builder.HasKey(p => p.Prompt);
        builder.Property(p => p.Prompt).HasColumnType("text").ValueGeneratedNever();
        builder.Property(p => p.ActiveVersion).HasColumnType("text").HasMaxLength(60).IsRequired();
        builder.Property(p => p.ActivatedAt).HasColumnType("timestamptz");
        builder.Property(p => p.Version).HasColumnType("integer").IsConcurrencyToken();

        // Les versions livrées avec cette migration.
        var seededAt = new DateTimeOffset(2026, 12, 25, 0, 0, 0, TimeSpan.Zero);
        builder.HasData(
            Seed(PromptFamily.CvAssistant, "cv-assistant/v9", new DateTimeOffset(2026, 12, 28, 0, 0, 0, TimeSpan.Zero)),
            Seed(PromptFamily.JobOfferReader, "job-offer-reader/v2", seededAt),
            Seed(PromptFamily.PhotoRetouch, "photo-retouch/v1", seededAt),
            Seed(PromptFamily.PostingReader, "posting-reader/v1", new DateTimeOffset(2026, 12, 31, 0, 0, 0, TimeSpan.Zero)));
    }

    private static ActivePromptVersionRecord Seed(string prompt, string version, DateTimeOffset at) =>
        new() { Prompt = prompt, ActiveVersion = version, ActivatedAt = at };
}

internal sealed class EfActivePromptVersionRepository(CvIaDbContext db, OutboxWriter outbox) : IActivePromptVersionRepository
{
    public async Task<ActivePromptVersion> Get(string family, CancellationToken cancellationToken)
    {
        var record = await db.ActivePromptVersions.SingleOrDefaultAsync(p => p.Prompt == family, cancellationToken);
        return record is null
            ? ActivePromptVersion.Unset(family)
            : ActivePromptVersion.Restore(record.Prompt, record.ActiveVersion, record.ActivatedAt, record.Version);
    }

    public Task Save(ActivePromptVersion active, CancellationToken cancellationToken)
    {
        var events = active.PullEvents();
        if (events.Count == 0)
        {
            return Task.CompletedTask;
        }

        if (active.IsNew)
        {
            // Version 1 : un second admin qui a lu « pas de choix » (version 0) sera refusé.
            db.ActivePromptVersions.Add(new ActivePromptVersionRecord
            {
                Prompt = active.Family,
                ActiveVersion = active.Chosen,
                ActivatedAt = active.ActivatedAt,
                Version = 1,
            });
        }
        else
        {
            var record = db.ActivePromptVersions.Local.Single(p => p.Prompt == active.Family);
            record.ActiveVersion = active.Chosen;
            record.ActivatedAt = active.ActivatedAt;
            db.Entry(record).Property(p => p.Version).OriginalValue = active.Version;
            record.Version = active.Version + 1;
        }

        outbox.Add(events);
        return Task.CompletedTask;
    }
}