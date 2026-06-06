using System;
using System.IO;
using System.Threading.Tasks;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using CalcioClash.data;

namespace CalcioClash.logic
{
    public class SquadManager
    {
        private FootballApiClient m_ApiClient;
        private const int k_timeBetweenUpdateSquads = 14;
        private readonly string r_SquadsFilePath = "squads_database.json";

        private Dictionary<int, TeamSquad> m_CachedSquads = new Dictionary<int, TeamSquad>();

        public Dictionary<int, TeamSquad> CachedSquads
        {
            get { return m_CachedSquads; }
            set { m_CachedSquads = value; }
        }

        public SquadManager(FootballApiClient i_ApiClient)
        {
            m_ApiClient = i_ApiClient;
            LoadSquadsFromDisk();
        }

        public async Task FetchAndCacheSquadAsync(int i_TeamId)
        {
            if (m_CachedSquads.ContainsKey(i_TeamId))
            {
                double daysOld = (DateTime.UtcNow - m_CachedSquads[i_TeamId].LastUpdated).TotalDays;

                if (daysOld < k_timeBetweenUpdateSquads)
                {
                    return;
                }
            }

            string rawJson = await m_ApiClient.GetRawJsonAsync($"players/squads?team={i_TeamId}");

            if (rawJson != null)
            {
                try
                {
                    JObject parsedJson = JObject.Parse(rawJson);
                    JToken responseArray = parsedJson["response"];

                    if (responseArray != null && responseArray.HasValues)
                    {
                        List<Player> teamSquad = new List<Player>();
                        JToken playersArray = responseArray[0]["players"];

                        if (playersArray != null)
                        {
                            foreach (JToken item in playersArray)
                            {
                                teamSquad.Add(new Player
                                {
                                    Id = (int)item["id"],
                                    Name = item["name"].ToString(),
                                    TeamId = i_TeamId,
                                    Position = item["position"].ToString(),
                                    ShirtNumber = item["number"].Type != JTokenType.Null ? (int?)item["number"] : null
                                });
                            }
                        }

                        teamSquad.Sort((a, b) => a.Name.CompareTo(b.Name));

                        TeamSquad newSquad = new TeamSquad
                        {
                            Players = teamSquad,
                            LastUpdated = DateTime.UtcNow
                        };

                        m_CachedSquads[i_TeamId] = newSquad;
                        SaveSquadsToDisk();
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"❌ Parsing Failure on Squad Fetch: {ex.Message}");
                }
            }
        }

        private void SaveSquadsToDisk()
        {
            try
            {
                string json = JsonConvert.SerializeObject(m_CachedSquads, Formatting.Indented);
                File.WriteAllText(r_SquadsFilePath, json);
            }
            catch (Exception ex) { Console.WriteLine($"WARNING: Save failed: {ex.Message}"); }
        }

        private void LoadSquadsFromDisk()
        {
            try
            {
                if (File.Exists(r_SquadsFilePath))
                {
                    string json = File.ReadAllText(r_SquadsFilePath);
                    m_CachedSquads = JsonConvert.DeserializeObject<Dictionary<int, TeamSquad>>(json) ?? new Dictionary<int, TeamSquad>();
                }
            }
            catch (Exception ex) { Console.WriteLine($"WARNING: Load failed: {ex.Message}"); }
        }
    }
}