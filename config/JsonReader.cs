using Newtonsoft.Json;
using System;
using System.IO;
using System.Threading.Tasks;

namespace CalcioClash.config
{
    public class ApiSettingsConfig
    {
        [JsonProperty("ApiKey")]
        public string ApiKey { get; set; }

        [JsonProperty("TokensPerDay")]
        public int TokensPerDay { get; set; }
    }
    public class ConfigJson
    {
        [JsonProperty("token")]
        public string Token { get; set; }

        [JsonProperty("prefix")]
        public string Prefix { get; set; }

        [JsonProperty("NeonConnection")]
        public string NeonConnection { get; set; }

        // Link the nested class here
        [JsonProperty("ApiSettings")]
        public ApiSettingsConfig ApiSettings { get; set; }
    }
    internal class JsonReader
    {
        public string m_token { get; private set; }
        public string m_prefix { get; private set; }
        public string m_apiKey { get; private set; }
        public int m_tokensPerDay { get; private set; }
        public string m_neonConnection { get; private set; }


        public async Task ReadJSON()
        {
            string configPath = Path.Combine(AppContext.BaseDirectory, "config.json");

            if (File.Exists(configPath))
            {
                using (StreamReader sr = new StreamReader(configPath))
                {
                    string json = await sr.ReadToEndAsync();
                    ConfigJson data = JsonConvert.DeserializeObject<ConfigJson>(json);

                    this.m_token = data.Token;
                    this.m_prefix = data.Prefix;
                    this.m_neonConnection = data.NeonConnection;

                    if (data.ApiSettings != null)
                    {
                        this.m_apiKey = data.ApiSettings.ApiKey;
                        this.m_tokensPerDay = data.ApiSettings.TokensPerDay;
                    }
                }
            }
            else
            {
                Console.WriteLine("⚠️ config.json not found! Relying entirely on Environment Variables.");
            }


            string envToken = Environment.GetEnvironmentVariable("DISCORD_TOKEN");
            if (!string.IsNullOrEmpty(envToken))
                this.m_token = envToken;

            string envPrefix = Environment.GetEnvironmentVariable("BOT_PREFIX");
            if (!string.IsNullOrEmpty(envPrefix))
                this.m_prefix = envPrefix;

            string envNeon = Environment.GetEnvironmentVariable("NEON_DB_CONNECTION");
            if (!string.IsNullOrEmpty(envNeon))
                this.m_neonConnection = envNeon;

            string envApiKey = Environment.GetEnvironmentVariable("API_SPORTS_KEY");
            if (!string.IsNullOrEmpty(envApiKey))
                this.m_apiKey = envApiKey;

            string envTokensPerDay = Environment.GetEnvironmentVariable("API_TOKENS_PER_DAY");
            if (!string.IsNullOrEmpty(envTokensPerDay) && int.TryParse(envTokensPerDay, out int parsedTokens))
            {
                this.m_tokensPerDay = parsedTokens;
            }
        }
  
    }

    internal sealed class JSONStracture {
        public string token { get; set; }
        public string prefix { get; set; }
        public ApiSettingsStructure ApiSettings { get; set; }

        internal sealed class ApiSettingsStructure
        {
            public string ApiKey { get; set; }
            public int TokensPerDay { get; set; }
        }
    }
}
