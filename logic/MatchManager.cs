using CalcioClash.config;
using CalcioClash.data;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Linq;
using Microsoft.EntityFrameworkCore;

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
                using (var db = new database.CalcioDbContext())
                {
                    var trackedTeams = await db.ServerTeams.Select(st => st.TeamId).Distinct().ToListAsync();
                    foreach (int teamId in trackedTeams)
                    {
                        activeTeamIds.Add(teamId);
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

                    await SaveUpcomingMatchesToDatabaseAsync();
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

            Console.WriteLine($"🆕 Promoted/New Team Discovered: {m_CachedTeams[teamId].Name}");

            File.WriteAllText(r_TeamsDatabasePath, Newtonsoft.Json.JsonConvert.SerializeObject(m_CachedTeams, Newtonsoft.Json.Formatting.Indented));

            // 🔴 THE FIX: Ensure the new team exists in Neon so squad foreign keys don't break
            using (var db = new database.CalcioDbContext())
            {
                bool teamExists = db.Teams.Any(t => t.TeamId == teamId);
                if (!teamExists)
                {
                    db.Teams.Add(new database.DBTeam
                    {
                        TeamId = teamId,
                        Name = m_CachedTeams[teamId].Name,
                        LogoUrl = m_CachedTeams[teamId].LogoUrl
                    });
                    db.SaveChanges();
                    Console.WriteLine($"💾 Saved new team '{m_CachedTeams[teamId].Name}' to Neon database.");
                }
            }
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
        public async Task SaveUpcomingMatchesToDatabaseAsync()
        {
            using (var db = new database.CalcioDbContext())
            {
                foreach (var kvp in m_UpcomingMatches)
                {
                    Match logicMatch = kvp.Value;

                    // Check if the match already exists in Neon
                    var dbMatch = await db.Matches.FindAsync(logicMatch.Id);

                    if (dbMatch == null)
                    {
                        // It's a new fixture, create it
                        dbMatch = new DbMatch { MatchId = logicMatch.Id };
                        db.Matches.Add(dbMatch);
                    }

                    // Update the data (this catches score updates and status changes)
                    dbMatch.HomeTeamId = logicMatch.HomeTeamId;
                    dbMatch.AwayTeamId = logicMatch.AwayTeamId;
                    dbMatch.MatchDate = logicMatch.MatchDate;
                    dbMatch.Status = logicMatch.Status;
                    dbMatch.HomeScore = logicMatch.HomeScore;
                    dbMatch.AwayScore = logicMatch.AwayScore;
                    dbMatch.MvpPlayerId = logicMatch.MvpPlayerId;

                    if (logicMatch.GoalscorerIds.Count > 0)
                        dbMatch.GoalscorerIdsCsv = string.Join(",", logicMatch.GoalscorerIds);

                    if (logicMatch.AssisterIds.Count > 0)
                        dbMatch.AssisterIdsCsv = string.Join(",", logicMatch.AssisterIds);
                }

                // Push all changes to Neon at once for efficiency
                await db.SaveChangesAsync();
            }
        }
        public async Task LoadUpcomingMatchesFromDatabaseAsync()
        {
            Console.WriteLine("🔄 Loading active matches from PostgreSQL database...");

            using (var db = new database.CalcioDbContext())
            {
                DateTime bufferTime = DateTime.UtcNow.AddDays(-3);

                var activeDbMatches = await db.Matches
                    .Where(m => m.MatchDate >= bufferTime)
                    .ToListAsync();

                m_UpcomingMatches.Clear();

                foreach (var dbMatch in activeDbMatches)
                {
                    m_UpcomingMatches[dbMatch.MatchId] = new Match
                    {
                        Id = dbMatch.MatchId,
                        HomeTeamId = dbMatch.HomeTeamId,
                        AwayTeamId = dbMatch.AwayTeamId,
                        MatchDate = dbMatch.MatchDate,
                        Status = dbMatch.Status,
                        HomeScore = dbMatch.HomeScore,
                        AwayScore = dbMatch.AwayScore,
                        MvpPlayerId = dbMatch.MvpPlayerId,

                        // Parse CSVs back to Lists safely
                        GoalscorerIds = string.IsNullOrEmpty(dbMatch.GoalscorerIdsCsv) ? new List<int>() : dbMatch.GoalscorerIdsCsv.Split(',').Select(int.Parse).ToList(),
                        AssisterIds = string.IsNullOrEmpty(dbMatch.AssisterIdsCsv) ? new List<int>() : dbMatch.AssisterIdsCsv.Split(',').Select(int.Parse).ToList()
                    };
                }

                Console.WriteLine($"✅ Successfully loaded {m_UpcomingMatches.Count} matches into live memory.");
            }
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