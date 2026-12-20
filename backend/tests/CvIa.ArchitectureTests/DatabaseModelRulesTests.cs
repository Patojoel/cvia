using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.ArchitectureTests;

/// <summary>Les règles des tables (skill table-design), vérifiées sur le modèle EF Core.</summary>
public sealed class DatabaseModelRulesTests
{
    [Fact]
    public void The_real_model_follows_the_table_rules()
    {
        using var db = new CvIaDbContext(OptionsFor<CvIaDbContext>());

        Assert.Empty(DatabaseModelRules.Violations(db));
    }

    [Fact]
    public void Detects_a_table_with_more_than_seven_columns()
    {
        using var db = new BadDbContext(OptionsFor<BadDbContext>());

        Assert.Contains("wide_rows : 8 colonnes (7 au plus)", DatabaseModelRules.Violations(db));
    }

    [Fact]
    public void Detects_a_status_column()
    {
        using var db = new BadDbContext(OptionsFor<BadDbContext>());

        Assert.Contains(
            "orders.status : statut stocké (utiliser _states et _completed_steps)",
            DatabaseModelRules.Violations(db));
    }

    [Fact]
    public void Detects_a_key_generated_by_the_database()
    {
        using var db = new BadDbContext(OptionsFor<BadDbContext>());

        Assert.Contains("orders.id : clé générée par la base (ValueGeneratedNever attendu)", DatabaseModelRules.Violations(db));
    }

    [Fact]
    public void Accepts_a_table_that_follows_every_rule()
    {
        using var db = new BadDbContext(OptionsFor<BadDbContext>());

        Assert.DoesNotContain(DatabaseModelRules.Violations(db), violation => violation.StartsWith("good_rows", StringComparison.Ordinal));
    }

    /// <summary>Aucune connexion n'est ouverte : on ne lit que le modèle.</summary>
    private static DbContextOptions<TContext> OptionsFor<TContext>() where TContext : DbContext =>
        new DbContextOptionsBuilder<TContext>()
            .UseNpgsql("Host=unused")
            .UseSnakeCaseNamingConvention()
            .Options;

    // --- Un modèle volontairement fautif ---

    private sealed class WideRow
    {
        public Guid Id { get; set; }
        public string A { get; set; } = "";
        public string B { get; set; } = "";
        public string C { get; set; } = "";
        public string D { get; set; } = "";
        public string E { get; set; } = "";
        public string F { get; set; } = "";
        public string G { get; set; } = "";
    }

    private sealed class Order
    {
        public int Id { get; set; }
        public string Status { get; set; } = "";
    }

    private sealed class GoodRow
    {
        public Guid Id { get; set; }
        public string Label { get; set; } = "";
    }

    private sealed class BadDbContext(DbContextOptions<BadDbContext> options) : DbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<WideRow>().ToTable("wide_rows").Property(row => row.Id).ValueGeneratedNever();
            modelBuilder.Entity<Order>().ToTable("orders");
            modelBuilder.Entity<GoodRow>().ToTable("good_rows").Property(row => row.Id).ValueGeneratedNever();
        }
    }
}