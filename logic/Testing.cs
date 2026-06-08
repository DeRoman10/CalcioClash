using System;
using System.Collections.Generic;
using CalcioClash.data;
using Newtonsoft.Json;
using System.IO; // Make sure this is added at the top
using Newtonsoft.Json;

namespace CalcioClash.logic
{
    public static class TestingUtility
    {
        public static void PopulateFakeGames()
        {
            // Clear out old state for a clean test execution
            Program.Matches.CachedTeams.Clear();
            Program.Matches.UpcomingMatches.Clear();
            Program.Squads.CachedSquads.Clear();

            // --- 1. SEED FAKE TEAMS ---
            Team roma = new Team { Id = 497, Name = "AS Roma" };
            Team lazio = new Team { Id = 488, Name = "Lazio" };
            Team milan = new Team { Id = 489, Name = "AC Milan" };

            Program.Matches.CachedTeams[roma.Id] = roma;
            Program.Matches.CachedTeams[lazio.Id] = lazio;
            Program.Matches.CachedTeams[milan.Id] = milan;

            // --- 2. SEED EXPANDED ROSTERS Using TeamSquad ---

            // AS Roma Squad
            TeamSquad romaSquad = new TeamSquad { LastUpdated = DateTime.UtcNow };
            romaSquad.Players.Add(new Player { Id = 10, Name = "Paulo Dybala", TeamId = 497 });
            romaSquad.Players.Add(new Player { Id = 12, Name = "Donyell Malen", TeamId = 497 });
            romaSquad.Players.Add(new Player { Id = 13, Name = "Bryan Cristante", TeamId = 497 });
            romaSquad.Players.Add(new Player { Id = 14, Name = "Gianluca Mancini", TeamId = 497 });
            romaSquad.Players.Add(new Player { Id = 15, Name = "Evan Ndicka", TeamId = 497 });
            romaSquad.Players.Add(new Player { Id = 16, Name = "Mile Svilar", TeamId = 497 });

            // Lazio Squad
            TeamSquad lazioSquad = new TeamSquad { LastUpdated = DateTime.UtcNow };
            lazioSquad.Players.Add(new Player { Id = 20, Name = "Mattia Zaccagni", TeamId = 488 });
            lazioSquad.Players.Add(new Player { Id = 21, Name = "Taty Castellanos", TeamId = 488 });
            lazioSquad.Players.Add(new Player { Id = 22, Name = "Matteo Guendouzi", TeamId = 488 });
            lazioSquad.Players.Add(new Player { Id = 23, Name = "Alessio Romagnoli", TeamId = 488 });
            lazioSquad.Players.Add(new Player { Id = 24, Name = "Gustav Isaksen", TeamId = 488 });

            // AC Milan Squad
            TeamSquad milanSquad = new TeamSquad { LastUpdated = DateTime.UtcNow };
            milanSquad.Players.Add(new Player { Id = 30, Name = "Rafael Leao", TeamId = 489 });
            milanSquad.Players.Add(new Player { Id = 31, Name = "Alvaro Morata", TeamId = 489 });
            milanSquad.Players.Add(new Player { Id = 32, Name = "Christian Pulisic", TeamId = 489 });
            milanSquad.Players.Add(new Player { Id = 33, Name = "Theo Hernandez", TeamId = 489 });
            milanSquad.Players.Add(new Player { Id = 34, Name = "Tijjani Reijnders", TeamId = 489 });
            milanSquad.Players.Add(new Player { Id = 35, Name = "Fikayo Tomori", TeamId = 489 });

            Program.Squads.CachedSquads.Add(497, romaSquad);
            Program.Squads.CachedSquads.Add(488, lazioSquad);
            Program.Squads.CachedSquads.Add(489, milanSquad);

            // --- 3. SEED FAKE MATCHES ---
            DateTime currentUtcTime = DateTime.UtcNow;

            Match activeDerby = new Match
            {
                Id = 8883,
                HomeTeamId = 497, // Roma
                AwayTeamId = 488, // Lazio
                MatchDate = currentUtcTime.AddDays(3),
                Status = MatchStatus.NotStarted,
                HomeScore = 0,
                AwayScore = 0
            };

            Match futureBigMatch = new Match
            {
                Id = 8882,
                HomeTeamId = 489, // Milan
                AwayTeamId = 497, // Roma
                MatchDate = currentUtcTime.AddDays(8),
                Status = MatchStatus.NotStarted,
                HomeScore = 0,
                AwayScore = 0
            };


            TryAddMatchSafely(activeDerby);
            TryAddMatchSafely(futureBigMatch);

            Console.WriteLine("🧪 [TESTING] Squad lists updated with REAL API Team IDs!"); // [cite: 436]
        }

        private static void TryAddMatchSafely(Match i_Match)
        {
            if (Program.Matches.UpcomingMatches.ContainsKey(i_Match.Id))
            {
                Console.WriteLine($"⚠️ COLLISION WARNING: A match with ID {i_Match.Id} already exists! Skipping insertion.");
            }
            else
            {
                Program.Matches.UpcomingMatches[i_Match.Id] = i_Match;
            }
        }
        public static void SaveSquadsToJson(string i_FilePath = "squads_database.json")
        {
            // If Squads hasn't been initialized yet, just stop here
            if (Program.Squads == null)
            {
                Console.WriteLine("⚠️ Cannot save squads: SquadManager is not initialized.");
                return;
            }

            string json = JsonConvert.SerializeObject(Program.Squads.CachedSquads, Formatting.Indented);
            File.WriteAllText(i_FilePath, json);
            Console.WriteLine($"✅ Squads saved successfully to {i_FilePath}");
        }
    }
}