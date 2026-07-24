using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CalcioClash.database
{
    public class DbServerProfile
    {
        [Key]
        public Guid ProfileId { get; set; } = Guid.NewGuid();

        public ulong ServerId { get; set; }
        [ForeignKey("ServerId")]
        public virtual DbServer Server { get; set; }

        public ulong DiscordUserId { get; set; }
        public string Username { get; set; }
        public int Score { get; set; }
        public int TotalPredictions { get; set; }
        public int ExactScoresGuessed { get; set; }

        public virtual ICollection<DbPrediction> Predictions { get; set; } = new List<DbPrediction>();
    }
}