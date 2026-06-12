using System;
using System.IO;
using System.Threading.Tasks;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json;
using CalcioClash.config;
using CalcioClash.data;

namespace CalcioClash.logic
{
    public class GetTeams
    {
        private readonly string r_TeamsDatabasePath = "teams_database.json";

        public async Task InitializeTeamsAsync(MatchManager i_MatchManager)
        {
            if (File.Exists(r_TeamsDatabasePath))
            {
                string json = File.ReadAllText(r_TeamsDatabasePath);

                try
                {
                    // 1. Try loading it in the new Dictionary format
                    i_MatchManager.CachedTeams = JsonConvert.DeserializeObject<Dictionary<int, Team>>(json);
                }
                catch (JsonSerializationException)
                {
                    // 2. MIGRATION BLOCK: If it fails, it means the file is still in the old List format!
                    Console.WriteLine(" Old database format detected. Migrating List to Dictionary...");

                    List<Team> oldListFormat = JsonConvert.DeserializeObject<List<Team>>(json);
                    i_MatchManager.CachedTeams = new Dictionary<int, Team>();

                    foreach (Team team in oldListFormat)
                    {
                        i_MatchManager.CachedTeams[team.Id] = team;
                    }

                    // Save it immediately so it's a Dictionary next time you boot up
                    File.WriteAllText(r_TeamsDatabasePath, JsonConvert.SerializeObject(i_MatchManager.CachedTeams, Formatting.Indented));
                    Console.WriteLine(" Migration complete!");
                }

                Console.WriteLine($" Loaded {i_MatchManager.CachedTeams.Count} full team objects from local database.");
                return;
            }

            Console.WriteLine(" No local teams database found. Downloading top leagues from API...");

            int[] leaguesToFetch = new int[]
            {
                135,                      // PRIORITY: Italy (Serie A)
                39, 140, 78, 61,               // Elite Europe (Premier League, La Liga, Bundesliga, Ligue 1)
                1, 2, 3, 4, 5, 6, 9, 11, 13, 17, 22, // World Cup, UCL, UEL, Euros, Nations League, Copa America, Sudamericana, Libertadores, rest of nations continents cups
                71, 88, 94, 106, 128, 144, 179, 197, 203, 207, 218, 253, 262, 292, 307, 351, 848 // Global Competitions
            };

            foreach (int leagueId in leaguesToFetch)
            {
                int targetSeason = GetCorrectSeasonForLeague(leagueId);

                // Ask the MatchManager for the raw data
                string rawJson = await i_MatchManager.GetRawTeamsFromLeagueAsync(leagueId, targetSeason);

                if (!string.IsNullOrEmpty(rawJson))
                {
                    JObject parsedJson = JObject.Parse(rawJson);

                    if (parsedJson["errors"] != null && parsedJson["errors"].HasValues)
                    {
                        Console.WriteLine($"❌ API Error on League {leagueId}: {parsedJson["errors"].ToString(Formatting.None)}");
                    }
                    else
                    {
                        JToken responseArray = parsedJson["response"];

                        if (responseArray != null && responseArray.HasValues)
                        {
                            int teamsAddedThisLeague = 0;

                            foreach (JToken item in responseArray)
                            {
                                int teamId = (int)item["team"]["id"];

                                // Check dictionary to avoid duplicates
                                if (!i_MatchManager.CachedTeams.ContainsKey(teamId))
                                {
                                    string teamName = item["team"]["name"].ToString();
                                    string logoUrl = item["team"]["logo"].ToString();

                                    i_MatchManager.CachedTeams[teamId] = new Team
                                    {
                                        Id = teamId,
                                        Name = teamName,
                                        LogoUrl = logoUrl
                                    };
                                    teamsAddedThisLeague++;
                                }
                            }

                            Console.WriteLine($" League {leagueId} fully loaded ({teamsAddedThisLeague} new teams cached).");
                        }
                    }
                }

                Console.WriteLine($" Waiting 6.5s to respect rate limits...");
                await Task.Delay(DiscordBotSettings.k_HeavyApiRateLimitDelayMs);
            }

            List<Team> manualTeamsToAdd = new List<Team>
            {
                new Team { Id = 633, Name = "Hapoel Tel Aviv", LogoUrl = "https://media.api-sports.io/football/teams/633.png" },
                
                // Example of how easy it is to add more later:
                // new Team { Id = 999, Name = "Future Club", LogoUrl = "https://link.png" },
                // new Team { Id = 888, Name = "Another Club", LogoUrl = "https://link.png" }
            };

            foreach (Team manualTeam in manualTeamsToAdd)
            {
                if (!i_MatchManager.CachedTeams.ContainsKey(manualTeam.Id))
                {
                    i_MatchManager.CachedTeams[manualTeam.Id] = manualTeam;
                    Console.WriteLine($" 🔴 Added {manualTeam.Name} manually to the database.");
                }
            }

            if (i_MatchManager.CachedTeams.Count > 0)
            {
                string jsonToSave = JsonConvert.SerializeObject(i_MatchManager.CachedTeams, Formatting.Indented);
                File.WriteAllText(r_TeamsDatabasePath, jsonToSave);

                Console.WriteLine($" Successfully downloaded and saved {i_MatchManager.CachedTeams.Count} teams to the hard drive!");
            }
        }

        private int GetCorrectSeasonForLeague(int i_LeagueId)
        {
            switch (i_LeagueId)
            {
                case 1: return 2022; // World Cup
                case 4: return 2024; // Euros
                case 9: return 2024; // Copa America
                case 5: return 2024; // UEFA Nations League
            }
            return 2024;
        }
    }
}