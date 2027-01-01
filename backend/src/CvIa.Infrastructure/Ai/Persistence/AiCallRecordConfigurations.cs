using CvIa.Domain.Ai;
using CvIa.Infrastructure.Identity.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CvIa.Infrastructure.Ai.Persistence;

internal sealed class AiCallRecordConfiguration : IEntityTypeConfiguration<AiCallRecord>
{
    public void Configure(EntityTypeBuilder<AiCallRecord> builder)
    {
        var actions = string.Join(",", AiActions.All.Select(action => $"'{action}'"));
        builder.ToTable("ai_calls", table =>
        {
            table.HasCheckConstraint("ck_ai_calls_action", $"action IN ({actions})");
            table.HasCheckConstraint("ck_ai_calls_ui_language", "ui_language IN ('fr','en')");
        });
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(c => c.UserId).HasColumnType("uuid");
        builder.Property(c => c.JobId).HasColumnType("uuid");
        builder.Property(c => c.CountryCode).HasColumnType("char(2)");
        builder.Property(c => c.UiLanguage).HasColumnType("text").HasMaxLength(2);
        builder.Property(c => c.Action).HasColumnType("text").IsRequired();
        builder.Property(c => c.CalledAt).HasColumnType("timestamptz");

        builder.HasIndex(c => c.CalledAt).HasDatabaseName("ix_ai_calls_called_at");
        builder.HasIndex(c => c.UserId).HasDatabaseName("ix_ai_calls_user");
        // UC-119 R10 : le coût d'un essai est celui de sa tâche.
        builder.HasIndex(c => c.JobId).HasDatabaseName("ix_ai_calls_job");
        // R5 : à la purge du compte, l'appel et son coût restent, sans lien avec une personne.
        builder.HasOne<UserRecord>().WithMany().HasForeignKey(c => c.UserId).OnDelete(DeleteBehavior.SetNull);
    }
}

internal sealed class AiCallResultRecordConfiguration : IEntityTypeConfiguration<AiCallResultRecord>
{
    public void Configure(EntityTypeBuilder<AiCallResultRecord> builder)
    {
        var outcomes = string.Join(",", AiCallOutcomes.All.Select(outcome => $"'{outcome}'"));
        builder.ToTable("ai_call_results", table =>
        {
            table.HasCheckConstraint("ck_ai_call_results_outcome", $"outcome IN ({outcomes})");
            table.HasCheckConstraint("ck_ai_call_results_cost", "cost_usd_micros IS NULL OR cost_usd_micros >= 0");
        });
        builder.HasKey(r => r.CallId);
        builder.Property(r => r.CallId).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(r => r.Model).HasColumnType("text").IsRequired();
        builder.Property(r => r.PromptVersion).HasColumnType("text").IsRequired();
        builder.Property(r => r.Outcome).HasColumnType("text").IsRequired();
        builder.Property(r => r.InputTokens).HasColumnType("integer");
        builder.Property(r => r.OutputTokens).HasColumnType("integer");
        builder.Property(r => r.CostUsdMicros).HasColumnType("bigint");

        builder.HasOne<AiCallRecord>().WithOne().HasForeignKey<AiCallResultRecord>(r => r.CallId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class AiModelPriceRecordConfiguration : IEntityTypeConfiguration<AiModelPriceRecord>
{
    public void Configure(EntityTypeBuilder<AiModelPriceRecord> builder)
    {
        builder.ToTable("ai_model_prices", table => table.HasCheckConstraint(
            "ck_ai_model_prices_amounts", "input_usd_micros_per_mtok >= 0 AND output_usd_micros_per_mtok >= 0"));
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(p => p.Model).HasColumnType("text").IsRequired();
        builder.Property(p => p.ValidFrom).HasColumnType("timestamptz");
        builder.Property(p => p.InputUsdMicrosPerMtok).HasColumnType("bigint");
        builder.Property(p => p.OutputUsdMicrosPerMtok).HasColumnType("bigint");
        builder.HasIndex(p => new { p.Model, p.ValidFrom }).IsUnique().HasDatabaseName("ux_ai_model_prices_model_from");

        // Le double scénarisé (Development et Test, jamais en production), puis les modèles Gemini : tarifs publics du 2026-12-01.
        builder.HasData(
            Price("0193d5a0-0000-7000-8000-0000000a1000", "scripted", new DateOnly(2026, 1, 1), 100_000, 400_000),
            Price("0193d5a0-0000-7000-8000-0000000a1001", "gemini-3.5-flash-lite", new DateOnly(2026, 12, 1), 300_000, 2_500_000),
            Price("0193d5a0-0000-7000-8000-0000000a1002", "gemini-3.1-flash-image", new DateOnly(2026, 12, 1), 500_000, 60_000_000));
    }

    private static AiModelPriceRecord Price(string id, string model, DateOnly from, long input, long output) => new()
    {
        Id = Guid.Parse(id),
        Model = model,
        ValidFrom = new DateTimeOffset(from, TimeOnly.MinValue, TimeSpan.Zero),
        InputUsdMicrosPerMtok = input,
        OutputUsdMicrosPerMtok = output,
    };
}