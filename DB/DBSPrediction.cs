using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CalcioClash.database
{
    public class DbPrediction
    {
        [Key]
        public Guid PredictionId { get; set; } = Guid.NewGuid();

        // Link to the user profile who made it
        public Guid ProfileId { get; set; }
        [ForeignKey("ProfileId")]
        public virtual DbServerProfile Profile { get; set; }

        public int MatchId { get; set; }

        [ForeignKey("MatchId")]
        public virtual DbMatch Match { get; set; }

        // Core Prediction Data
        public int HomeScore { get; set; }
        public int AwayScore { get; set; }
        public int? MvpPlayerId { get; set; }

        // Deep Stats
        public int? HomeCorners { get; set; }
        public int? AwayCorners { get; set; }
        public int? HomeYellowCards { get; set; }
        public int? AwayYellowCards { get; set; }
        public int? HomeRedCards { get; set; }
        public int? AwayRedCards { get; set; }

        public int? HomeTotalShots { get; set; }
        public int? AwayTotalShots { get; set; }
        public int? HomeFouls { get; set; }
        public int? AwayFouls { get; set; }

        public string GoalscorerIdsCsv { get; set; } = "";
        public string AssisterIdsCsv { get; set; } = "";
    }
}