using CalcioClash.config;
using CalcioClash.data;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using System.Linq;
using CalcioClash.database;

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

                        m_CachedSquads[i_TeamId] = new TeamSquad
                        {
                            Players = teamSquad,
                            LastUpdated = DateTime.UtcNow
                        };

                        using (var db = new database.CalcioDbContext())
                        {
                            var oldPlayers = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.ToListAsync(
                                System.Linq.Queryable.Where(db.Players, p => p.TeamId == i_TeamId));
                            db.Players.RemoveRange(oldPlayers);

                            foreach (var p in teamSquad)
                            {
                                db.Players.Add(new DbPlayer
                                {
                                    PlayerId = p.Id,
                                    Name = p.Name,
                                    Position = p.Position,
                                    ShirtNumber = p.ShirtNumber,
                                    TeamId = i_TeamId
                                });
                            }

                            await db.SaveChangesAsync();
                            Console.WriteLine($"💾 Saved fresh squad for Team {i_TeamId} to Neon PostgreSQL.");
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"❌ Parsing Failure on Squad Fetch: {ex.Message}");
                }
            }
        }


        public async Task LoadSquadsFromDatabaseAsync()
        {
            Console.WriteLine("🔄 Loading all squads from PostgreSQL database...");

            using (var db = new database.CalcioDbContext())
            {
                // Fetch all players at once (much faster than querying team by team)
                var allDbPlayers = await db.Players.ToListAsync();

                m_CachedSquads.Clear();

                // Group players by their TeamId
                var groupedByTeam = allDbPlayers.GroupBy(p => p.TeamId);

                foreach (var group in groupedByTeam)
                {
                    int teamId = group.Key;
                    List<Player> teamRoster = new List<Player>();

                    foreach (var dbPlayer in group)
                    {
                        teamRoster.Add(new Player
                        {
                            Id = dbPlayer.PlayerId,
                            Name = dbPlayer.Name,
                            Position = dbPlayer.Position,
                            ShirtNumber = dbPlayer.ShirtNumber,
                            TeamId = dbPlayer.TeamId
                        });
                    }

                    // Sort alphabetically for the autocomplete menu
                    teamRoster.Sort((a, b) => a.Name.CompareTo(b.Name));

                    m_CachedSquads[teamId] = new TeamSquad
                    {
                        Players = teamRoster,
                        LastUpdated = DateTime.UtcNow // Reset freshness timer on boot
                    };
                }

                Console.WriteLine($"✅ Successfully loaded {m_CachedSquads.Count} team squads into memory.");
            }
        }
    }
}