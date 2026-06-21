using System.IO;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace CalcioClash.config
{
    internal class JsonReader
    {
        private string m_token;
        private string m_prefix;
        private string m_apiKey;
        private int m_tokensPerDay;
        public string token
        { 
            get 
            { 
                return m_token;
            }
         }
        public string prefix
        { 
            get 
            { 
                return m_prefix;
            }
        }
        public string apiKey
        {
            get
            {
                return m_apiKey;
            }
        }
        public int tokensPerDay
        {
            get
            {
                return m_tokensPerDay;
            }
        }

        public async Task ReadJSON()
        {
            using (StreamReader r = new StreamReader("config.json"))
            {
                string json = await r.ReadToEndAsync();
                JSONStracture data = JsonConvert.DeserializeObject<JSONStracture>(json);
                m_token = data.token;
                m_prefix = data.prefix;
                m_apiKey = data.ApiSettings.ApiKey;
                m_tokensPerDay = data.ApiSettings.TokensPerDay;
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
