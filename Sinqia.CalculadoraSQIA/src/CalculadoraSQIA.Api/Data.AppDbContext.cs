using CalculadoraSQIA.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace CalculadoraSQIA.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Cotacao> Cotacoes => Set<Cotacao>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Cotacao>().ToTable("Cotacao");
        modelBuilder.Entity<Cotacao>().HasKey(c => c.Id);
        modelBuilder.Entity<Cotacao>().Property(c => c.Data).HasConversion<DateOnlyConverter>();
        modelBuilder.Entity<Cotacao>().HasIndex(c => new { c.Data, c.Indexador }).IsUnique(false);
    }
}

public class DateOnlyConverter : Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<DateOnly, string>
{
    public DateOnlyConverter() : base(
        v => v.ToString("yyyy-MM-dd"),
        v => DateOnly.Parse(v))
    { }
}
