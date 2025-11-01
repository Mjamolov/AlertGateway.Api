using AlertGateway.Api.v1.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace AlertGateway.Api.v1.Data;

public class AlertsDb : DbContext
{
    public AlertsDb(DbContextOptions<AlertsDb> options) : base(options) { }

    public DbSet<Project> Projects => Set<Project>();
    public DbSet<AlertLog> AlertLogs => Set<AlertLog>();
    public DbSet<NotificationRoute> NotificationRoutes => Set<NotificationRoute>();

    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.Entity<Project>().HasIndex(p => p.ProjectId).IsUnique();
        mb.Entity<Project>().HasIndex(p => p.ApiKey).IsUnique();
        mb.Entity<Project>().Property(p => p.ApiKey).UseCollation("Latin1_General_100_BIN2");

        mb.Entity<AlertLog>().HasIndex(a => a.EventId);
        mb.Entity<AlertLog>().HasIndex(a => a.ProjectDbId);
        mb.Entity<AlertLog>()
            .HasCheckConstraint("CK_AlertLogs_TagsJson_IsJson", "TagsJson IS NULL OR ISJSON(TagsJson)=1");

        mb.Entity<NotificationRoute>().HasIndex(r => r.ProjectDbId);
        mb.Entity<NotificationRoute>()
            .HasIndex(r => new { r.ProjectDbId, r.Env, r.Service, r.Severity });
    }
}