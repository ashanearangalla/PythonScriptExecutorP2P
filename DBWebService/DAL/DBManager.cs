using System.Net.Sockets;
using DBWebService.Models;
using Microsoft.EntityFrameworkCore;

namespace DBWebService.DAL
{
    public class DBManager : DbContext
    {
        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder.UseSqlite(@"Data Source = p2p.db;");
        }
        public DbSet<Client> Clients { get; set; }
        public DbSet<Job> Jobs { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Job>()
                .HasOne(j => j.Client)
                .WithMany(c => c.Jobs)
                .HasForeignKey(j => j.ClientID)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Job>()
                .HasOne<Client>()
                .WithMany()
                .HasForeignKey(j => j.RunningClientID);

        }
    }
}
