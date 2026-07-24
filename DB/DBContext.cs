using Microsoft.EntityFrameworkCore;

namespace CalcioClash.database
{
    public class CalcioDbContext : DbContext
    {
        // These DbSets represent your actual database tables in Oracle
        public DbSet<DbServer> Servers { get; set; }
        public DbSet<DbServerProfile> ServerProfiles { get; set; }
        public DbSet<DbPrediction> Predictions { get; set; }
        public DbSet<DbServerTeam> ServerTeams { get; set; }
        public DbSet<DBTeam> Teams { get; set; }
        public DbSet<DbPlayer> Players { get; set; }
        public DbSet<DbMatch> Matches { get; set; }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                optionsBuilder.UseNpgsql(Program.DbConnectionString);
            }
        }
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<DbServerProfile>()
                .HasIndex(p => new { p.ServerId, p.DiscordUserId })
                .IsUnique();

            modelBuilder.Entity<DbPrediction>()
                .HasIndex(p => new { p.ProfileId, p.MatchId })
                .IsUnique();
        }
    }
}