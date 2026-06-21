using System;
using System.Net.Http;
using System.Threading.Tasks;

namespace CalcioClash.logic
{
    public class FootballApiClient
    {
        private HttpClient m_Client;
        private TokenRateLimiter m_RateLimiter;

        public FootballApiClient(string i_ApiKey, TokenRateLimiter i_RateLimiter)
        {
            m_Client = new HttpClient();
            m_Client.BaseAddress = new Uri("https://v3.football.api-sports.io/");
            m_Client.DefaultRequestHeaders.Add("x-apisports-key", i_ApiKey);
            m_Client.DefaultRequestHeaders.Add("Accept", "application/json");

            m_RateLimiter = i_RateLimiter;
        }

        public async Task<string> GetRawJsonAsync(string i_Endpoint, bool i_IsSystemTask = false)
        {
            var completionSource = new TaskCompletionSource<string>();

            Func<Task> apiCallTask = async () =>
            {
                try
                {
                    HttpResponseMessage response = await m_Client.GetAsync(i_Endpoint);
                    if (response.IsSuccessStatusCode)
                    {
                        completionSource.SetResult(await response.Content.ReadAsStringAsync());
                    }
                    else
                    {
                        Console.WriteLine($"❌ API HTTP Error {(int)response.StatusCode} on endpoint: {i_Endpoint}");
                        completionSource.SetResult(null);
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"❌ Network Failure on {i_Endpoint}: {ex.Message}");
                    completionSource.SetResult(null);
                }
            };

            try
            {
                await m_RateLimiter.ExecuteRequestAsync(apiCallTask, i_IsSystemTask);
                return await completionSource.Task;
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                return null; 
            }
        }
    }
}