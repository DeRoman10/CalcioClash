using CalcioClash.data;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

public class DbMatch
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)] // API-Sports Fixture ID
    public int MatchId { get; set; }

    public int HomeTeamId { get; set; }
    public int AwayTeamId { get; set; }
    public DateTime MatchDate { get; set; }
    public MatchStatus Status { get; set; }

    // Core Scores
    public int? HomeScore { get; set; }
    public int? AwayScore { get; set; }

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

    public DateTime? FinalWhistleDetectedAt { get; set; }
    public int? MvpPlayerId { get; set; }

    // Storing lists of IDs as Comma-Separated Strings for simplicity
    public string GoalscorerIdsCsv { get; set; } = "";
    public string AssisterIdsCsv { get; set; } = "";
}