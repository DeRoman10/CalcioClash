using System.IO;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace CalcioClash.config
{
    internal class JsonReader
    {
        private string m_token;
        private string m_prefix;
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

        public async Task ReadJSON()
        {
            using (StreamReader r = new StreamReader("config.json"))
            {
                string json = await r.ReadToEndAsync();
                JSONStracture data = JsonConvert.DeserializeObject<JSONStracture>(json);
                m_token = data.token;
                m_prefix = data.prefix;
            }
        }


    }

    internal sealed class JSONStracture {
        public string token { get; set; }
        public string prefix { get; set; }
    }
}
