using System;
using System.IO;
using System.Threading.Tasks;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json;

using CalcioClash.data;

namespace CalcioClash.logic
{
    public class GetTeams
    {
        private readonly string r_TeamsDatabasePath = "teams_database.json";

        public async Task InitializeTeamsAsync(FootballApiService apiService)
        {
            // 1. Try to load from disk first
            if (File.Exists(r_TeamsDatabasePath))
            {
                string json = File.ReadAllText(r_TeamsDatabasePath);

                // Using JsonConvert to instantly deserialize the JSON into our Team objects!
                apiService.CachedTeams = JsonConvert.DeserializeObject<List<Team>>(json);

                Console.WriteLine($" Loaded {apiService.CachedTeams.Count} full team objects from local database.");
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

                // Ask the dumb messenger for the raw data
                string rawJson = await apiService.GetRawTeamsFromLeagueAsync(leagueId, targetSeason);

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
                            List<Team> teamsForThisLeague = new List<Team>();

                            foreach (JToken item in responseArray)
                            {
                                int teamId = (int)item["team"]["id"];
                                string teamName = item["team"]["name"].ToString();
                                string logoUrl = item["team"]["logo"].ToString();


                                teamsForThisLeague.Add(new Team
                                {
                                    Id = teamId,
                                    Name = teamName,
                                    LogoUrl = logoUrl
                                });
                            }

                            teamsForThisLeague.Sort((teamA, teamB) => teamA.Name.CompareTo(teamB.Name));

                            int teamsAddedThisLeague = 0;
                            foreach (Team newTeam in teamsForThisLeague)
                            {
                                bool teamExists = false;
                                foreach (Team existingTeam in apiService.CachedTeams)
                                {
                                    if (existingTeam.Id == newTeam.Id)
                                    {
                                        teamExists = true;
                                        break;
                                    }
                                }

                                if (!teamExists)
                                {
                                    apiService.CachedTeams.Add(newTeam);
                                    teamsAddedThisLeague++;
                                }
                            }

                            Console.WriteLine($" League {leagueId} fully loaded ({teamsAddedThisLeague} new teams cached and sorted).");
                        }
                    }
                }

                Console.WriteLine($" Waiting 6.5s to respect rate limits...");
                await Task.Delay(6500);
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
                bool teamExists = false;
                foreach (Team existingTeam in apiService.CachedTeams)
                {
                    if (existingTeam.Id == manualTeam.Id)
                    {
                        teamExists = true;
                        break;
                    }
                }

                if (!teamExists)
                {
                    apiService.CachedTeams.Add(manualTeam);
                    Console.WriteLine($" 🔴 Added {manualTeam.Name} manually to the database.");
                }
            }


            if (apiService.CachedTeams.Count > 0)
            {
                string jsonToSave = JsonConvert.SerializeObject(apiService.CachedTeams, Formatting.Indented);
                File.WriteAllText(r_TeamsDatabasePath, jsonToSave);

                Console.WriteLine($" Successfully downloaded and saved {apiService.CachedTeams.Count} teams to the hard drive!");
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