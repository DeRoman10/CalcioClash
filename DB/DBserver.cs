using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CalcioClash.database
{
    public class DbServer
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.None)] // Discord Server ID is the PK
        public ulong ServerId { get; set; }

        public ulong PredictionChannelId { get; set; }
        public ulong LeaderboardChannelId { get; set; }

        public string AnnouncedMatchesCsv { get; set; } = "";
        public string AnnouncedResultsCsv { get; set; } = "";
        public string ClosedMatchesCsv { get; set; } = "";

        public string PredictionRulesJson { get; set; } = "";

        public virtual ICollection<DbServerProfile> ServerProfiles { get; set; } = new List<DbServerProfile>();
        public virtual ICollection<DbServerTeam> TrackedTeams { get; set; } = new List<DbServerTeam>();
    }
}