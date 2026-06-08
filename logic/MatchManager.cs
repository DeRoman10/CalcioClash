using System;
using System.IO;
using System.Threading.Tasks;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using CalcioClash.data;

namespace CalcioClash.logic
{
    public class MatchManager
    {
        private FootballApiClient m_ApiClient;
        private SquadManager m_SquadManager;

        private Dictionary<int, Match> m_UpcomingMatches = new Dictionary<int, Match>();
        private readonly string r_UpcomingMatchesFilePath = "upcoming_matches_cache.json";

        private const int k_timeBetweenUpdateMatch = 2;
        private readonly TimeSpan r_CacheDuration = TimeSpan.FromHours(k_timeBetweenUpdateMatch);
        private readonly string r_CacheFilePath = "live_matches_cache.json";
        private string m_CachedLiveMatches = null;
        private DateTime m_LastFetchTime = DateTime.MinValue;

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

        public async Task FetchUpcomingMatchesByLeagueAsync(int i_LeagueId, int i_Season)
        {
            string rawJson = await m_ApiClient.GetRawJsonAsync($"fixtures?league={i_LeagueId}&season={i_Season}");

            if (rawJson != null)
            {
                JObject parsedJson = JObject.Parse(rawJson);
                JToken responseArray = parsedJson["response"];

                if (responseArray != null && responseArray.HasValues)
                {
                    DateTime rightNow = DateTime.UtcNow;
                    DateTime lookAheadWindow = rightNow.AddDays(4);

                    foreach (JToken item in responseArray)
                    {
                        DateTime matchDate = DateTime.Parse(item["fixture"]["date"].ToString(), null, System.Globalization.DateTimeStyles.RoundtripKind);

                        if (matchDate > rightNow && matchDate <= lookAheadWindow)
                        {
                            int matchId = (int)item["fixture"]["id"];
                            Match upcomingMatch = new Match
                            {
                                Id = matchId,
                                HomeTeamId = (int)item["teams"]["home"]["id"],
                                AwayTeamId = (int)item["teams"]["away"]["id"],
                                MatchDate = matchDate,
                                Status = ParseMatchStatus(item["fixture"]["status"]["short"].ToString()),
                                HomeScore = item["goals"]["home"].Type != JTokenType.Null ? (int?)item["goals"]["home"] : null,
                                AwayScore = item["goals"]["away"].Type != JTokenType.Null ? (int?)item["goals"]["away"] : null
                            };

                            // Dictionary ensures NO DUPLICATE match IDs
                            m_UpcomingMatches[matchId] = upcomingMatch;
                            await m_SquadManager.FetchAndCacheSquadAsync(upcomingMatch.HomeTeamId);
                            await m_SquadManager.FetchAndCacheSquadAsync(upcomingMatch.AwayTeamId);
                        }
                    }
                    SaveUpcomingMatchesToDisk();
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
                        Console.WriteLine("Loaded live matches from hard drive cache.");
                    }
                }
            }
            catch (Exception ex) { Console.WriteLine($"WARNING: Failed to read live match cache file: {ex.Message}"); }
        }

        public async Task<string> GetRawTeamsFromLeagueAsync(int i_LeagueId, int i_Season)
        {
            return await m_ApiClient.GetRawJsonAsync($"teams?league={i_LeagueId}&season={i_Season}");
        }
    }
}