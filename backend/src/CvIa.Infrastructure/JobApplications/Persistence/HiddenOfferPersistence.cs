using CvIa.Domain.JobApplications;
using CvIa.Infrastructure.Identity.Persistence;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CvIa.Infrastructure.JobApplications.Persistence;

/// <summary>
/// UC-113 R6 : une offre retirée du tableau. Son id est celui d'une offre trouvée, reçue d'une alerte ou donnée : pas de clé étrangère, une
/// ligne sans offre est effacée par <see cref="ExpiredContactsPurger"/>.
/// </summary>
internal sealed class HiddenOfferRecord
{
    public Guid UserId { get; set; }
    public Guid OfferId { get; set; }
    public DateTimeOffset HiddenAt { get; set; }
}

internal sealed class HiddenOfferRecordConfiguration : IEntityTypeConfiguration<HiddenOfferRecord>
{
    public void Configure(EntityTypeBuilder<HiddenOfferRecord> builder)
    {
        builder.ToTable("hidden_offers");
        builder.HasKey(h => new { h.UserId, h.OfferId });
        builder.Property(h => h.UserId).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(h => h.OfferId).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(h => h.HiddenAt).HasColumnType("timestamptz");
        builder.HasOne<UserRecord>().WithMany().HasForeignKey(h => h.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class EfHiddenOfferRepository(CvIaDbContext db) : IHiddenOfferRepository
{
    public async Task<bool> IsMine(Guid userId, Guid offerId, CancellationToken cancellationToken) =>
        await db.JobOffers.AnyAsync(o => o.Id == offerId && o.UserId == userId, cancellationToken)
        || await db.JobSearchResults.AnyAsync(r => r.Id == offerId && r.UserId == userId, cancellationToken)
        || await db.JobAlertOffers.AnyAsync(o => o.Id == offerId && o.UserId == userId, cancellationToken);

    public async Task Hide(Guid userId, Guid offerId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (!await db.HiddenOffers.AnyAsync(h => h.UserId == userId && h.OfferId == offerId, cancellationToken))
        {
            db.HiddenOffers.Add(new HiddenOfferRecord { UserId = userId, OfferId = offerId, HiddenAt = now });
        }
    }
}