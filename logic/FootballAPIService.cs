using System;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace CalcioClash.logic
{
    public class FootballApiService
    {
        private HttpClient m_Client;
        private static string s_CachedLiveMatches = null;
        private static DateTime s_LastFetchTime = DateTime.MinValue;
        private static readonly TimeSpan s_CacheDuration = TimeSpan.FromHours(2);
        private readonly string r_CacheFilePath = "live_matches_cache.json";
        private readonly string r_TeamsDatabasePath = "teams_database.json";

        public List<string> m_CachedTeamNames = new List<string>();

        public FootballApiService(string i_ApiKey)
        {
            m_Client = new HttpClient();
            m_Client.BaseAddress = new Uri("https://v3.football.api-sports.io/");
            m_Client.DefaultRequestHeaders.Add("x-apisports-key", i_ApiKey);
            m_Client.DefaultRequestHeaders.Add("Accept", "application/json");

            LoadCacheFromDisk();
        }

        public async Task InitializeTeamsAsync()
        {
            if (File.Exists(r_TeamsDatabasePath))
            {
                string json = File.ReadAllText(r_TeamsDatabasePath);
                JArray loadedTeams = JArray.Parse(json);

                foreach (JToken teamToken in loadedTeams)
                {
                    CachedTeamNames.Add(teamToken.ToString());
                }

                Console.WriteLine($" Loaded {CachedTeamNames.Count} teams from permanent local database.");
                return;
            }

            Console.WriteLine(" No local teams database found. Downloading top leagues from API...");

            // Priority Ordered: Top-flight Israel and Italy are fetched first. No second divisions are included.
            int[] leaguesToFetch = new int[]
            {
                135,                      // PRIORITY: Italy (Serie A)
                39, 140, 78, 61,               // Elite Europe (Premier League, La Liga, Bundesliga, Ligue 1)
                1, 2, 3, 4, 5, 9, 11, 13, 17,  // World Cup, UCL, UEL, Euros, Nations League, Copa America, Sudamericana, Libertadores, AFC CL
                383, 71, 88, 94, 106, 128, 144, 179, 197, 203, 207, 218, 253, 262, 292, 307, 351, 848 // Global Competitions
            };

            foreach (int leagueId in leaguesToFetch)
            {
                try
                {
                    int targetSeason = GetCorrectSeasonForLeague(leagueId);

                    HttpResponseMessage response = await m_Client.GetAsync($"teams?league={leagueId}&season={targetSeason}");
                    if (response.IsSuccessStatusCode)
                    {
                        string jsonResult = await response.Content.ReadAsStringAsync();
                        JObject parsedJson = JObject.Parse(jsonResult);

                        if (parsedJson["errors"] != null && parsedJson["errors"].HasValues)
                        {
                            Console.WriteLine($"❌ API Error on League {leagueId}: {parsedJson["errors"].ToString(Newtonsoft.Json.Formatting.None)}");
                        }
                        else
                        {
                            JToken responseArray = parsedJson["response"];

                            if (responseArray != null && responseArray.HasValues)
                            {
                                List<string> leagueTeams = new List<string>();
                                foreach (JToken item in responseArray)
                                {
                                    string teamName = item["team"]["name"].ToString();
                                    leagueTeams.Add(teamName);
                                }

                                // Sort alphabetically within this specific league bucket
                                leagueTeams.Sort();

                                int teamsAddedThisLeague = 0;
                                foreach (string teamName in leagueTeams)
                                {
                                    bool teamExists = false;
                                    foreach (string existingTeam in CachedTeamNames)
                                    {
                                        if (existingTeam.ToLower() == teamName.ToLower())
                                        {
                                            teamExists = true;
                                            break;
                                        }
                                    }

                                    if (!teamExists)
                                    {
                                        CachedTeamNames.Add(teamName);
                                        teamsAddedThisLeague++;
                                    }
                                }
                                Console.WriteLine($" League {leagueId} fully loaded ({teamsAddedThisLeague} new teams cached).");
                            }
                            else
                            {
                                Console.WriteLine($" League {leagueId} returned 0 teams for season {targetSeason}.");
                            }
                        }
                    }
                    else
                    {
                        Console.WriteLine($" HTTP Error {(int)response.StatusCode} ({response.ReasonPhrase}) on League {leagueId}.");
                    }

                    Console.WriteLine($" Waiting 6.5s to respect rate limits...");
                    await Task.Delay(6500);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"WARNING: Failed to fetch league {leagueId}: {ex.Message}");
                }
            }

            // --- MANUAL OVERRIDE: Exactly one specific team explicitly added ---
            string[] manualOverrides = new string[]
            {
                "Hapoel Tel Aviv"
            };

            foreach (string manualTeam in manualOverrides)
            {
                bool teamExists = false;
                foreach (string existingTeam in CachedTeamNames)
                {
                    if (existingTeam.ToLower() == manualTeam.ToLower())
                    {
                        teamExists = true;
                        break;
                    }
                }

                if (!teamExists)
                {
                    CachedTeamNames.Add(manualTeam);
                    Console.WriteLine($" Added {manualTeam} manually to the database.");
                }
            }

            // Save the prioritize-ordered bucket arrays permanently
            if (CachedTeamNames.Count > 0)
            {
                JArray teamsArrayToSave = new JArray();
                foreach (string team in CachedTeamNames)
                {
                    teamsArrayToSave.Add(team);
                }

                File.WriteAllText(r_TeamsDatabasePath, teamsArrayToSave.ToString());
                Console.WriteLine($" Successfully downloaded and saved {CachedTeamNames.Count} prioritized teams to the hard drive!");
            }
            else
            {
                Console.WriteLine(" Critical Error: No teams were downloaded. Database file was not created.");
            }
        }

        private void LoadCacheFromDisk()
        {
            try
            {
                if (File.Exists(r_CacheFilePath))
                {
                    DateTime fileAge = File.GetLastWriteTimeUtc(r_CacheFilePath);

                    if ((DateTime.UtcNow - fileAge) < s_CacheDuration)
                    {
                        s_CachedLiveMatches = File.ReadAllText(r_CacheFilePath);
                        s_LastFetchTime = fileAge;
                        Console.WriteLine("Loaded live matches from hard drive cache.");
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"WARNING: Failed to read match cache file: {ex.Message}");
            }
        }

        public async Task<string> GetLiveMatchesAsync()
        {
            if (s_CachedLiveMatches != null && (DateTime.UtcNow - s_LastFetchTime) < s_CacheDuration)
            {
                return s_CachedLiveMatches;
            }

            try
            {
                HttpResponseMessage response = await m_Client.GetAsync("fixtures?live=all");

                if (response.IsSuccessStatusCode)
                {
                    string jsonResult = await response.Content.ReadAsStringAsync();
                    s_CachedLiveMatches = jsonResult;
                    s_LastFetchTime = DateTime.UtcNow;
                    File.WriteAllText(r_CacheFilePath, jsonResult);

                    return s_CachedLiveMatches;
                }

                return s_CachedLiveMatches ?? $"Error: API returned status {response.StatusCode}";
            }
            catch (Exception ex)
            {
                return $"Network Failure: {ex.Message}";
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

        public List<string> CachedTeamNames
        {
            get => m_CachedTeamNames;
            set => m_CachedTeamNames = value;
        }
    }
}