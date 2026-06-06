using System;
using System.Net.Http;
using System.Threading.Tasks;

namespace CalcioClash.logic
{
    public class FootballApiClient
    {
        private HttpClient m_Client;

        public FootballApiClient(string i_ApiKey)
        {
            m_Client = new HttpClient();
            m_Client.BaseAddress = new Uri("https://v3.football.api-sports.io/");
            m_Client.DefaultRequestHeaders.Add("x-apisports-key", i_ApiKey);
            m_Client.DefaultRequestHeaders.Add("Accept", "application/json");
        }

        public async Task<string> GetRawJsonAsync(string i_Endpoint)
        {
            try
            {
                HttpResponseMessage response = await m_Client.GetAsync(i_Endpoint);
                if (response.IsSuccessStatusCode)
                {
                    return await response.Content.ReadAsStringAsync();
                }
                Console.WriteLine($"❌ API HTTP Error {(int)response.StatusCode} on endpoint: {i_Endpoint}");
                return null;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Network Failure on {i_Endpoint}: {ex.Message}");
                return null;
            }
        }
    }
}