using Microsoft.EntityFrameworkCore;
using NetwarmAnalytics.API.Models;

namespace NetwarmAnalytics.API.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<HeatingContour> HeatingContours => Set<HeatingContour>();
    public DbSet<LeakIncident> LeakIncidents => Set<LeakIncident>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<HeatingContour>().HasData(
            new HeatingContour { Id = 1, Name = "Магистраль ТМ-1 (Северная)", District = "Ленинский район", MaxImbalancePct = 0.50m },
            new HeatingContour { Id = 2, Name = "Магистраль ТМ-2 (Центральная)", District = "Октябрьский район", MaxImbalancePct = 0.45m },
            new HeatingContour { Id = 3, Name = "Контур ЦТП-14 (Заднепровье)", District = "Октябрьский район", MaxImbalancePct = 0.60m }
        );
    }
}
