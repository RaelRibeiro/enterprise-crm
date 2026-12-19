using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

public sealed class Pipeline(DbContextOptions<Pipeline> options) : DbContext(options)
{
    public DbSet<Deal> Deals => Set<Deal>();
    public DbSet<Audit> History => Set<Audit>();
}

public record NewDeal(string Company, long Cents);
public record Change(string Stage, int Version);

[Index(nameof(Tenant), nameof(Stage))]
public sealed class Deal
{
    public Guid Id { get; set; } = Guid.NewGuid();
    [MaxLength(80)] public required string Tenant { get; set; }
    public required string Company { get; set; }
    public long Cents { get; set; }
    public string Stage { get; set; } = "Open";
    [ConcurrencyCheck] public int Version { get; set; } = 1;
}

public sealed class Audit
{
    public long Id { get; set; }
    public required string Tenant { get; set; }
    public Guid DealId { get; set; }
    public required string Stage { get; set; }
    public DateTime ChangedAt { get; set; } = DateTime.UtcNow;
}
