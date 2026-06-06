using System;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;
using System.Collections.Generic;
using CalcioClash.data; // Added reference to your data models

namespace CalcioClash.logic
{
    public class FootballApiService
    {
        private HttpClient m_Client;
        private static string s_CachedLiveMatches = null;
        private static DateTime s_LastFetchTime = DateTime.MinValue;
        private static readonly TimeSpan s_CacheDuration = TimeSpan.FromHours(2);
        private readonly string r_CacheFilePath = "live_matches_cache.json";
        private List<Team> m_CachedTeams = new List<Team>();

        public FootballApiService(string i_ApiKey)
        {
            m_Client = new HttpClient();
            m_Client.BaseAddress = new Uri("https://v3.football.api-sports.io/");
            m_Client.DefaultRequestHeaders.Add("x-apisports-key", i_ApiKey);
            m_Client.DefaultRequestHeaders.Add("Accept", "application/json");

            LoadCacheFromDisk();
        }

        public async Task<string> GetRawTeamsFromLeagueAsync(int leagueId, int season)
        {
            try
            {
                HttpResponseMessage response = await m_Client.GetAsync($"teams?league={leagueId}&season={season}");
                if (response.IsSuccessStatusCode)
                {
                    return await response.Content.ReadAsStringAsync();
                }
                Console.WriteLine($" HTTP Error {(int)response.StatusCode} on League {leagueId}.");
                return null;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Network Failure on League {leagueId}: {ex.Message}");
                return null;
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

        public List<Team> CachedTeams
        {
            get { return m_CachedTeams; }
            set { m_CachedTeams = value; }
        }
    }
}