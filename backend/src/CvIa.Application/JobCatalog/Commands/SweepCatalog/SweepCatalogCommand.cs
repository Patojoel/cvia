using CvIa.Application.JobCatalog.Ports;
using CvIa.Application.Shared;

namespace CvIa.Application.JobCatalog.Commands.SweepCatalog;

/// <summary>Un lot de 500 au plus, dans sa transaction.</summary>
public sealed record SweepCatalogCommand(CatalogSweep Sweep, DateOnly Night) : ICommand<SweepCatalogResponse>;