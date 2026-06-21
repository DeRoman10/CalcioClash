using System;
using System.IO;
using System.Threading.Tasks;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using CalcioClash.data;
using CalcioClash.config;

namespace CalcioClash.logic
{
    public class SquadManager
    {
        private FootballApiClient m_ApiClient;
        private readonly string r_SquadsFilePath = "squads_database.json";

        private Dictionary<int, TeamSquad> m_CachedSquads = new Dictionary<int, TeamSquad>();
        private int m_FetchesThisSweep = 0;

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

        public void ResetSweepCounter()
        {
            m_FetchesThisSweep = 0;
        }

        public async Task FetchAndCacheSquadAsync(int i_TeamId)
        {
            bool hasMatchImminently = false;
            DateTime rightNow = DateTime.UtcNow;

            foreach (Match match in Program.Matches.UpcomingMatches.Values)
            {
                if ((match.HomeTeamId == i_TeamId || match.AwayTeamId == i_TeamId) &&
                    (match.MatchDate - rightNow).TotalHours <= DiscordBotSettings.k_UrgentMatchThresholdHours)
                {
                    hasMatchImminently = true;
                    break;
                }
            }

            if (m_CachedSquads.TryGetValue(i_TeamId, out TeamSquad cachedSquad))
            {
                double daysOld = (rightNow - cachedSquad.LastUpdated).TotalDays;
                int currentMonth = rightNow.Month;
                bool isTransferWindowActive = currentMonth == (int)Month.January || (currentMonth >= (int)Month.June && currentMonth <= (int)Month.September);

                int requiredFreshness = (isTransferWindowActive && hasMatchImminently) ?
                    DiscordBotSettings.k_FastSquadRefreshDays : DiscordBotSettings.k_SlowSquadRefreshDays;

                if (daysOld < requiredFreshness)
                {
                    return;
                }
            }

            if (!hasMatchImminently)
            {
                if (m_FetchesThisSweep >= DiscordBotSettings.k_MaxSquadFetchesPerSweep)
                {
                    Console.WriteLine($"⏳ Throttle reached. Delaying Squad {i_TeamId} (No immediate matches).");
                    return;
                }
                m_FetchesThisSweep++;
            }
            else
            {
                Console.WriteLine($"🚨 PRIORITY UPDATE: Fetching Squad {i_TeamId} because they play within {DiscordBotSettings.k_UrgentMatchThresholdHours} hours!");
            }

            string rawJson = await m_ApiClient.GetRawJsonAsync($"players/squads?team={i_TeamId}", true);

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

                        m_CachedSquads[i_TeamId] = new TeamSquad
                        {
                            Players = teamSquad,
                            LastUpdated = DateTime.UtcNow
                        };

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
            try { File.WriteAllText(r_SquadsFilePath, JsonConvert.SerializeObject(m_CachedSquads, Formatting.Indented)); }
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