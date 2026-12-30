using CvIa.Application.Shared;
using CvIa.Domain.Portfolios;

namespace CvIa.Application.Portfolios.Commands.PublishSite;

/// <summary>UC-110 : mettre son site en ligne, ou changer son adresse et ses réglages.</summary>
public sealed record PublishSiteCommand(Guid UserId, SitePublication Publication) : ICommand<PublishSiteResponse>, IRetriedOnConcurrencyConflict;