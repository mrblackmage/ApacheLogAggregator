using ApacheLogAggregator.Api.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Abstractions;
using System.Net;

namespace ApacheLogAggregator.Api.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<User> Users => Set<User>();
        public DbSet<ApacheLogEntry> LogEntries => Set<ApacheLogEntry>();
        public DbSet<DownloadTask> DownloadTasks => Set<DownloadTask>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<User>()
                .HasIndex(u => u.Username).IsUnique();
            modelBuilder.Entity<ApacheLogEntry>()
                .HasIndex(e => e.Timestamp);
            modelBuilder.Entity<ApacheLogEntry>()
                .HasIndex(e => e.Ip);
            modelBuilder.Entity<ApacheLogEntry>()
                .HasIndex(e => e.Url);
        }
    }
}
