using ArchUnitNET.Domain;
using ArchUnitNET.Loader;
using ArchUnitNET.xUnitV3;

using static ArchUnitNET.Fluent.ArchRuleDefinition;

using Assembly = System.Reflection.Assembly;

namespace CvIa.ArchitectureTests;

public sealed class LayerRules
{
    private static readonly Assembly DomainAssembly = Assembly.Load("CvIa.Domain");
    private static readonly Assembly ApplicationAssembly = Assembly.Load("CvIa.Application");

    private static readonly Architecture Architecture = new ArchLoader()
        .LoadAssemblies(DomainAssembly, ApplicationAssembly)
        .Build();

    [Fact]
    public void Domain_depends_only_on_the_base_library() =>
        Types().That().ResideInAssembly(DomainAssembly)
            .Should().NotDependOnAnyTypesThat()
            .ResideInNamespaceMatching(@"^(Microsoft|System\.Net|System\.IO|System\.Data)(\..*)?$")
            .Because("le métier ne fait ni I/O, ni réseau, ni base de données : tout passe par des ports")
            .Check(Architecture);

    [Fact]
    public void Application_does_not_know_persistence_nor_http() =>
        Types().That().ResideInAssembly(ApplicationAssembly)
            .Should().NotDependOnAnyTypesThat()
            .ResideInNamespaceMatching(@"^(Microsoft\.EntityFrameworkCore|Microsoft\.AspNetCore|Npgsql|System\.Net\.Http)(\..*)?$")
            .Because("les cas d'usage passent par des ports, implémentés dans Infrastructure")
            .Check(Architecture);
}