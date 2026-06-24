using System;
using System.IO;
using System.Threading.Tasks;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using CalcioClash.data;
using CalcioClash.config;

namespace CalcioClash.logic
{

    public class MatchManager
    {
        private FootballApiClient m_ApiClient;
        private SquadManager m_SquadManager;

        private Dictionary<int, Match> m_UpcomingMatches = new Dictionary<int, Match>();
        private readonly string r_UpcomingMatchesFilePath = "upcoming_matches_cache.json";
        private readonly string r_TeamsDatabasePath = "teams_database.json";

        private readonly TimeSpan r_CacheDuration = TimeSpan.FromHours(DiscordBotSettings.k_LiveMatchCacheDurationHours);
        private readonly string r_CacheFilePath = "live_matches_cache.json";
        private string m_CachedLiveMatches = null;
        private DateTime m_LastFetchTime = DateTime.MinValue;
        private bool m_IsFetching = false;

        private Dictionary<int, Team> m_CachedTeams = new Dictionary<int, Team>();

        public Dictionary<int, Match> UpcomingMatches { get { return m_UpcomingMatches; } set { m_UpcomingMatches = value; } }
        public Dictionary<int, Team> CachedTeams { get { return m_CachedTeams; } set { m_CachedTeams = value; } }

        public MatchManager(FootballApiClient i_ApiClient, SquadManager i_SquadManager)
        {
            m_ApiClient = i_ApiClient;
            m_SquadManager = i_SquadManager;
            LoadLiveCacheFromDisk();
            LoadUpcomingMatchesFromDisk();
        }

        public async Task DiscoverAndFetchActiveFixturesAsync()
        {
            if (m_IsFetching)
            {
                Console.WriteLine("⚠️ Discovery sweep is already running! Skipping duplicate call.");
                return;
            }

            m_IsFetching = true;

            try
            {
                m_SquadManager.ResetSweepCounter();

                HashSet<int> activeTeamIds = new HashSet<int>();
                foreach (var server in Program.Servers.Values)
                {
                    if (server.FavoriteTeams != null)
                    {
                        foreach (int teamId in server.FavoriteTeams) activeTeamIds.Add(teamId);
                    }
                }

                if (activeTeamIds.Count == 0) return;

                Console.WriteLine($"📡 Discovering leagues for {activeTeamIds.Count} unique active teams...");
                HashSet<int> leaguesToFetch = new HashSet<int>();

                int currentYear = GetCurrentSeasonYear();
                foreach (int teamId in activeTeamIds)
                {
                    string rawJson = await m_ApiClient.GetRawJsonAsync($"leagues?team={teamId}&current=true", true);
                    if (string.IsNullOrEmpty(rawJson)) continue;

                    try
                    {
                        Newtonsoft.Json.Linq.JObject parsedJson = Newtonsoft.Json.Linq.JObject.Parse(rawJson);
                        Newtonsoft.Json.Linq.JToken responseArray = parsedJson["response"];

                        if (responseArray != null && responseArray.HasValues)
                        {
                            foreach (Newtonsoft.Json.Linq.JToken item in responseArray)
                            {
                                leaguesToFetch.Add((int)item["league"]["id"]);
                            }
                        }
                    }
                    catch (Exception ex) { Console.WriteLine($"❌ Error parsing leagues for team {teamId}: {ex.Message}"); }

                    await Task.Delay(DiscordBotSettings.k_ApiCushionDelayMs);
                }


                Console.WriteLine($"🏁 Discovered {leaguesToFetch.Count} active leagues. Fetching upcoming matches...");
                foreach (int leagueId in leaguesToFetch)
                {
                    try
                    {
                        int correctSeason = GetCorrectSeasonForLeague(leagueId);

                        Console.WriteLine($"⏳ Fetching League ID: {leagueId} (Season {correctSeason})...");
                        await FetchUpcomingMatchesByLeagueAsync(leagueId, correctSeason, activeTeamIds);
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"⚠️ Skipping problematic League {leagueId}: {ex.Message}");
                    }

                    await Task.Delay(DiscordBotSettings.k_StandardApiDelayMs);
                }

                Console.WriteLine("✅ Finished fetching all available leagues.");
            }
            finally
            {
                m_IsFetching = false;
            }
        }

        public async Task FetchUpcomingMatchesByLeagueAsync(int i_LeagueId, int i_Season, HashSet<int> i_ActiveTeamIds)
        {
            DateTime rightNow = DateTime.UtcNow;
            DateTime lookAheadWindow = rightNow.AddDays(DiscordBotSettings.k_MaxDaysLookAheadMatches);

            // Format dates as YYYY-MM-DD for the API query string to prevent massive payloads
            string fromDate = rightNow.ToString("yyyy-MM-dd");
            string toDate = lookAheadWindow.ToString("yyyy-MM-dd");

            string endpoint = $"fixtures?league={i_LeagueId}&season={i_Season}&from={fromDate}&to={toDate}";
            string rawJson = await m_ApiClient.GetRawJsonAsync(endpoint, true);

            if (rawJson != null)
            {
                JObject parsedJson = JObject.Parse(rawJson);

                if (parsedJson["errors"] != null && parsedJson["errors"].HasValues)
                {
                    Console.WriteLine($"   --> ❌ API ERROR on League {i_LeagueId}: {parsedJson["errors"].ToString(Formatting.None)}");
                }

                JToken responseArray = parsedJson["response"];

                if (responseArray != null && responseArray.HasValues)
                {
                    int addedCount = 0;
                    HashSet<int> teamsToFetchSquadsFor = new HashSet<int>();

                    foreach (JToken item in responseArray)
                    {
                        DateTime matchDate = DateTime.Parse(item["fixture"]["date"].ToString(), null, System.Globalization.DateTimeStyles.RoundtripKind).ToUniversalTime();

                        if (matchDate > rightNow && matchDate <= lookAheadWindow)
                        {
                            int matchId = (int)item["fixture"]["id"];
                            int homeId = (int)item["teams"]["home"]["id"];
                            int awayId = (int)item["teams"]["away"]["id"];

                            if (!i_ActiveTeamIds.Contains(homeId) && !i_ActiveTeamIds.Contains(awayId))
                            {
                                continue;
                            }

                            if (!m_CachedTeams.ContainsKey(homeId)) CacheNewTeam(homeId, item["teams"]["home"]);
                            if (!m_CachedTeams.ContainsKey(awayId)) CacheNewTeam(awayId, item["teams"]["away"]);

                            Match upcomingMatch = new Match
                            {
                                Id = matchId,
                                HomeTeamId = homeId,
                                AwayTeamId = awayId,
                                MatchDate = matchDate,
                                Status = ParseMatchStatus(item["fixture"]["status"]["short"].ToString()),
                                HomeScore = item["goals"]["home"].Type != JTokenType.Null ? (int?)item["goals"]["home"] : null,
                                AwayScore = item["goals"]["away"].Type != JTokenType.Null ? (int?)item["goals"]["away"] : null
                            };

                            m_UpcomingMatches[matchId] = upcomingMatch;
                            addedCount++;

                            teamsToFetchSquadsFor.Add(homeId);
                            teamsToFetchSquadsFor.Add(awayId);
                        }
                    }

                    Console.WriteLine($"   ✅ Processed {addedCount} matches for League {i_LeagueId}. Syncing squads...");

                    foreach (int teamId in teamsToFetchSquadsFor)
                    {
                        await m_SquadManager.FetchAndCacheSquadAsync(teamId);
                    }

                    SaveUpcomingMatchesToDisk();
                }
            }
        }

        private void CacheNewTeam(int teamId, JToken teamData)
        {
            m_CachedTeams[teamId] = new Team
            {
                Id = teamId,
                Name = teamData["name"].ToString(),
                LogoUrl = teamData["logo"].ToString()
            };
            Console.WriteLine($"🆕 Promoted/New Team Cached: {m_CachedTeams[teamId].Name}");
            File.WriteAllText(r_TeamsDatabasePath, JsonConvert.SerializeObject(m_CachedTeams, Formatting.Indented));
        }

        public MatchStatus ParseMatchStatus(string i_ApiStatus)
        {
            switch (i_ApiStatus?.ToUpper())
            {
                case "1H": return MatchStatus.FirstHalf;
                case "2H": return MatchStatus.SecondHalf;
                case "HT": return MatchStatus.Halftime;
                case "ET": return MatchStatus.ExtraTime;
                case "P": return MatchStatus.PenaltyShootout;
                case "FT": return MatchStatus.FullTime;
                case "AET": return MatchStatus.AfterExtraTime;
                case "PEN": return MatchStatus.AfterPenalties;
                case "PST": return MatchStatus.Postponed;
                case "CANC": return MatchStatus.Cancelled;
                case "ABD": return MatchStatus.Abandoned;
                default: return MatchStatus.NotStarted;
            }
        }

        private void SaveUpcomingMatchesToDisk()
        {
            try { File.WriteAllText(r_UpcomingMatchesFilePath, JsonConvert.SerializeObject(m_UpcomingMatches, Formatting.Indented)); }
            catch (Exception ex) { Console.WriteLine($"WARNING: Save failed: {ex.Message}"); }
        }

        private void LoadUpcomingMatchesFromDisk()
        {
            try { if (File.Exists(r_UpcomingMatchesFilePath)) m_UpcomingMatches = JsonConvert.DeserializeObject<Dictionary<int, Match>>(File.ReadAllText(r_UpcomingMatchesFilePath)) ?? new Dictionary<int, Match>(); }
            catch (Exception ex) { Console.WriteLine($"WARNING: Load failed: {ex.Message}"); }
        }

        private void LoadLiveCacheFromDisk()
        {
            try
            {
                if (File.Exists(r_CacheFilePath))
                {
                    DateTime fileAge = File.GetLastWriteTimeUtc(r_CacheFilePath);
                    if ((DateTime.UtcNow - fileAge) < r_CacheDuration)
                    {
                        m_CachedLiveMatches = File.ReadAllText(r_CacheFilePath);
                        m_LastFetchTime = fileAge;
                    }
                }
            }
            catch (Exception ex) { }
        }

        public void PurgeOldMatches()
        {
            DateTime rightNow = DateTime.UtcNow;
            List<int> matchesToRemove = new List<int>();

            foreach (KeyValuePair<int, Match> kvp in m_UpcomingMatches)
            {
                Match match = kvp.Value;
                if (match.MatchDate < rightNow.AddDays(-3))
                {
                    matchesToRemove.Add(match.Id);
                }
            }

            if (matchesToRemove.Count == 0) return;

            foreach (int oldMatchId in matchesToRemove)
            {
                m_UpcomingMatches.Remove(oldMatchId);
            }

            foreach (ServerData server in Program.Servers.Values)
            {
                server.AnnouncedMatches.RemoveWhere(id => matchesToRemove.Contains(id));
                server.ClosedMatches.RemoveWhere(id => matchesToRemove.Contains(id));
                server.AnnouncedResults.RemoveWhere(id => matchesToRemove.Contains(id));
            }
            SaveUpcomingMatchesToDisk();
        }

        public async Task<string> GetRawTeamsFromLeagueAsync(int i_LeagueId, int i_Season)
        {
            return await m_ApiClient.GetRawJsonAsync($"teams?league={i_LeagueId}&season={i_Season}", true);
        }

        public static int GetCurrentSeasonYear()
        {
            DateTime now = DateTime.UtcNow;
            int currentMonth = now.Month;
            if (currentMonth >= (int)Month.January && currentMonth <= (int)Month.July)
            {
                return (now.Year - 1);
            }
            return now.Year;
        }

        public static int GetCorrectSeasonForLeague(int i_LeagueId)
        {
            switch (i_LeagueId)
            {
                case 1: return 2026; // World Cup
                case 4: return 2024; // Euros
                case 9: return 2024; // Copa America
                case 5: return 2026; // UEFA Nations League 
            }

            return GetCurrentSeasonYear();
        }
    }
}