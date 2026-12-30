using CvIa.Domain.Cv;
using CvIa.Domain.Portfolios;
using CvIa.Infrastructure.Ai.Persistence;
using CvIa.Infrastructure.Documents.Persistence;
using CvIa.Infrastructure.Identity.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CvIa.Infrastructure.Portfolios.Persistence;

internal sealed class PortfolioRecordConfiguration : IEntityTypeConfiguration<PortfolioRecord>
{
    public void Configure(EntityTypeBuilder<PortfolioRecord> builder)
    {
        builder.ToTable("portfolios", table => table.HasCheckConstraint("ck_portfolios_template", DocumentChecks.In("template", PortfolioTemplates.All)));
        builder.HasKey(p => p.UserId);
        builder.Property(p => p.UserId).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(p => p.Template).HasColumnType("text").HasMaxLength(20).IsRequired();
        builder.Property(p => p.Headline).HasColumnType("text").HasMaxLength(PortfolioRules.MaxHeadline).IsRequired();
        builder.Property(p => p.Intro).HasColumnType("text").HasMaxLength(PortfolioRules.MaxIntro).IsRequired();
        builder.Property(p => p.UpdatedAt).HasColumnType("timestamptz");
        builder.Property(p => p.Version).HasColumnType("integer").IsConcurrencyToken();
        builder.HasOne<UserRecord>().WithOne().HasForeignKey<PortfolioRecord>(p => p.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class PortfolioProjectRecordConfiguration : IEntityTypeConfiguration<PortfolioProjectRecord>
{
    public void Configure(EntityTypeBuilder<PortfolioProjectRecord> builder)
    {
        builder.ToTable("portfolio_projects");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(p => p.UserId).HasColumnType("uuid");
        builder.Property(p => p.Position).HasColumnType("integer");
        builder.Property(p => p.Title).HasColumnType("text").HasMaxLength(PortfolioRules.MaxTitle).IsRequired();
        builder.Property(p => p.Role).HasColumnType("text").HasMaxLength(PortfolioRules.MaxTitle).IsRequired();
        builder.Property(p => p.Description).HasColumnType("text").HasMaxLength(PortfolioRules.MaxDescription).IsRequired();
        builder.Property(p => p.Links).HasColumnType("text[]").IsRequired();
        builder.HasIndex(p => new { p.UserId, p.Position }).HasDatabaseName("ix_portfolio_projects_user_position");
        builder.HasOne<PortfolioRecord>().WithMany().HasForeignKey(p => p.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class PortfolioImageRecordConfiguration : IEntityTypeConfiguration<PortfolioImageRecord>
{
    public void Configure(EntityTypeBuilder<PortfolioImageRecord> builder)
    {
        builder.ToTable("portfolio_images", table =>
        {
            table.HasCheckConstraint("ck_portfolio_images_size", $"octet_length(content) <= {CvFiles.MaxPhotoBytes}");
            table.HasCheckConstraint("ck_portfolio_images_dimensions", "width > 0 AND height > 0");
        });
        builder.HasKey(i => i.Id);
        builder.Property(i => i.Id).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(i => i.UserId).HasColumnType("uuid");
        builder.Property(i => i.ProjectId).HasColumnType("uuid");
        builder.Property(i => i.Position).HasColumnType("integer");
        builder.Property(i => i.Content).HasColumnType("bytea").IsRequired();
        builder.Property(i => i.Width).HasColumnType("integer");
        builder.Property(i => i.Height).HasColumnType("integer");
        builder.HasIndex(i => i.UserId).HasDatabaseName("ix_portfolio_images_user");
        builder.HasIndex(i => new { i.ProjectId, i.Position }).HasDatabaseName("ix_portfolio_images_project_position");
        builder.HasOne<UserRecord>().WithMany().HasForeignKey(i => i.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<PortfolioProjectRecord>().WithMany().HasForeignKey(i => i.ProjectId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class ProjectDescriptionRecordConfiguration : IEntityTypeConfiguration<ProjectDescriptionRecord>
{
    public void Configure(EntityTypeBuilder<ProjectDescriptionRecord> builder)
    {
        builder.ToTable("project_descriptions");
        builder.HasKey(d => d.Id);
        builder.Property(d => d.Id).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(d => d.UserId).HasColumnType("uuid");
        builder.Property(d => d.JobId).HasColumnType("uuid");
        builder.Property(d => d.Text).HasColumnType("text").HasMaxLength(PortfolioRules.MaxDescription);
        builder.HasIndex(d => d.UserId).HasDatabaseName("ix_project_descriptions_user");
        builder.HasIndex(d => d.JobId).IsUnique().HasDatabaseName("ux_project_descriptions_job");
        builder.HasOne<UserRecord>().WithMany().HasForeignKey(d => d.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<AiJobRecord>().WithMany().HasForeignKey(d => d.JobId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class PortfolioStyleRecordConfiguration : IEntityTypeConfiguration<PortfolioStyleRecord>
{
    public void Configure(EntityTypeBuilder<PortfolioStyleRecord> builder)
    {
        builder.ToTable("portfolio_styles", table =>
            table.HasCheckConstraint("ck_portfolio_styles_palette", DocumentChecks.In("palette", PortfolioPalettes.All)));
        builder.HasKey(s => s.UserId);
        builder.Property(s => s.UserId).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(s => s.Palette).HasColumnType("text").HasMaxLength(20).IsRequired();
        builder.Property(s => s.HiddenSections).HasColumnType("text[]").IsRequired();
        builder.HasOne<PortfolioRecord>().WithOne().HasForeignKey<PortfolioStyleRecord>(s => s.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class PortfolioProjectFactsRecordConfiguration : IEntityTypeConfiguration<PortfolioProjectFactsRecord>
{
    public void Configure(EntityTypeBuilder<PortfolioProjectFactsRecord> builder)
    {
        builder.ToTable("portfolio_project_facts");
        builder.HasKey(f => f.ProjectId);
        builder.Property(f => f.ProjectId).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(f => f.UserId).HasColumnType("uuid");
        builder.Property(f => f.Year).HasColumnType("text").HasMaxLength(PortfolioRules.MaxYear).IsRequired();
        builder.Property(f => f.Place).HasColumnType("text").HasMaxLength(PortfolioRules.MaxPlace).IsRequired();
        builder.HasIndex(f => f.UserId).HasDatabaseName("ix_portfolio_project_facts_user");
        builder.HasOne<PortfolioProjectRecord>().WithOne().HasForeignKey<PortfolioProjectFactsRecord>(f => f.ProjectId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<UserRecord>().WithMany().HasForeignKey(f => f.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class PortfolioSiteRecordConfiguration : IEntityTypeConfiguration<PortfolioSiteRecord>
{
    /// <summary>L'index qui donne une adresse à un seul compte.</summary>
    public const string OneSitePerAddress = "ux_portfolio_sites_address";

    public void Configure(EntityTypeBuilder<PortfolioSiteRecord> builder)
    {
        builder.ToTable("portfolio_sites");
        builder.HasKey(s => s.UserId);
        builder.Property(s => s.UserId).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(s => s.Address).HasColumnType("text").HasMaxLength(SiteAddress.MaxLength).IsRequired();
        builder.Property(s => s.ShowsPhone).HasColumnType("boolean");
        builder.Property(s => s.IsListed).HasColumnType("boolean");
        builder.Property(s => s.PublishedAt).HasColumnType("timestamptz");
        builder.Property(s => s.Version).HasColumnType("integer").IsConcurrencyToken();
        builder.HasIndex(s => s.Address).IsUnique().HasDatabaseName(OneSitePerAddress);
        builder.HasOne<UserRecord>().WithOne().HasForeignKey<PortfolioSiteRecord>(s => s.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}