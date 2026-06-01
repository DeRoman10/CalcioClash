using System;
using System.IO; // Added to let us read/write files to the hard drive
using System.Net.Http;
using System.Threading.Tasks;

namespace CalcioClash.logic
{
    public class FootballApiService
    {
        private HttpClient m_Client;
        private static string s_CachedLiveMatches = null;
        private static DateTime s_LastFetchTime = DateTime.MinValue;
        private static readonly TimeSpan s_CacheDuration = TimeSpan.FromHours(2);

        private readonly string r_CacheFilePath = "live_matches_cache.json";

        public FootballApiService(string i_ApiKey)
        {
            m_Client = new HttpClient();
            m_Client.BaseAddress = new Uri("https://v3.football.api-sports.io/");
            m_Client.DefaultRequestHeaders.Add("x-apisports-key", i_ApiKey);
            m_Client.DefaultRequestHeaders.Add("Accept", "application/json");


            LoadCacheFromDisk(); // Try to load the data from the hard drive the moment the bot starts
        }

        private void LoadCacheFromDisk()
        {
            try
            {
                if (File.Exists(r_CacheFilePath))
                {
                    DateTime fileAge = File.GetLastWriteTimeUtc(r_CacheFilePath);

                    if ((DateTime.UtcNow - fileAge) < s_CacheDuration) // update the data
                    {
                        s_CachedLiveMatches = File.ReadAllText(r_CacheFilePath);
                        s_LastFetchTime = fileAge;
                        Console.WriteLine("Loaded matches from hard drive! API limit saved.");
                    }
                    else
                    {
                        Console.WriteLine("Hard drive cache is too old. Will fetch new data.");
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"WARNING Failed to read cache file from disk: {ex.Message}");
            }
        }

        public async Task<string> GetLiveMatchesAsync()
        {
            if (s_CachedLiveMatches != null && (DateTime.UtcNow - s_LastFetchTime) < s_CacheDuration)
            {
                Console.WriteLine("Data pulled from RAM Cache. No API limit used.");
                return s_CachedLiveMatches;
            }

            try
            {
                Console.WriteLine("Cache expired. Calling the official Football API...");
                HttpResponseMessage response = await m_Client.GetAsync("fixtures?live=all");

                if (response.IsSuccessStatusCode)
                {
                    string jsonResult = await response.Content.ReadAsStringAsync();

                    string fullPath = Path.GetFullPath(r_CacheFilePath);
                    Console.WriteLine($"DEBUG: Attempting to write file to: {fullPath}");

                    s_CachedLiveMatches = jsonResult;
                    s_LastFetchTime = DateTime.UtcNow;
                    File.WriteAllText(r_CacheFilePath, jsonResult);

                    return s_CachedLiveMatches;
                }
                else
                {
                    if (s_CachedLiveMatches != null)
                    {
                        Console.WriteLine("API failed. Using old backup cache.");
                        return s_CachedLiveMatches;
                    }

                    return $"Error: API returned status {response.StatusCode}";
                }
            }
            catch (Exception ex)
            {
                return $"Network Failure: {ex.Message}";
            }
        }
    }
}