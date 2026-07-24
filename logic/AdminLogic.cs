using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CalcioClash.data;
using CalcioClash.database;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;

namespace CalcioClash.logic
{
    public static class AdminLogic
    {
        public static async Task<string> ResetLeaderboardAsync(ulong i_ServerId)
        {
            using (var db = new CalcioDbContext())
            {
                var profiles = await db.ServerProfiles
                                       .Include(p => p.Predictions)
                                       .Where(p => p.ServerId == i_ServerId)
                                       .ToListAsync();

                if (!profiles.Any())
                {
                    return "⚠️ No users found on the leaderboard for this server.";
                }

                foreach (var profile in profiles)
                {
                    profile.Score = 0;
                    profile.ExactScoresGuessed = 0;

                    // Wipe the prediction history for the reset
                    db.Predictions.RemoveRange(profile.Predictions);
                }

                await db.SaveChangesAsync();
                return "✅ Leaderboard has been reset to 0 and all predictions cleared!";
            }
        }

        public static async Task<string> GetServerRulesAsync(ulong i_ServerId)
        {
            using (var db = new CalcioDbContext())
            {
                var server = await db.Servers.FirstOrDefaultAsync(s => s.ServerId == i_ServerId);

                Dictionary<string, PredictionRule> rules;

                // Parse custom rules if they exist, otherwise initialize the defaults
                if (server == null || string.IsNullOrEmpty(server.PredictionRulesJson))
                {
                    rules = PredictionRule.GetDefaultRules();
                }
                else
                {
                    rules = JsonConvert.DeserializeObject<Dictionary<string, PredictionRule>>(server.PredictionRulesJson);
                }

                string rulesText = "📜 **Current Server Prediction Rules:**\n\n";

                foreach (var rule in rules.Values)
                {
                    rulesText += $"🔹 **{rule.RuleName}:** {rule.BasePoints} Points";
                    if (rule.IsArrayInput && rule.PenaltyPoints > 0)
                    {
                        rulesText += $" (-{rule.PenaltyPoints} Penalty per miss, Max {rule.MaxSelections})";
                    }
                    rulesText += "\n";
                }

                return rulesText;
            }
        }

        public static async Task<string> UpdateRuleAsync(ulong i_ServerId, string i_RuleKey, long i_Points, long? i_MaxSelections, long? i_PenaltyPoints)
        {
            using (var db = new CalcioDbContext())
            {
                var server = await db.Servers.FirstOrDefaultAsync(s => s.ServerId == i_ServerId);
                if (server == null)
                {
                    server = new DbServer { ServerId = i_ServerId };
                    db.Servers.Add(server);
                }

                Dictionary<string, PredictionRule> rules;
                if (string.IsNullOrEmpty(server.PredictionRulesJson))
                {
                    rules = PredictionRule.GetDefaultRules();
                }
                else
                {
                    rules = JsonConvert.DeserializeObject<Dictionary<string, PredictionRule>>(server.PredictionRulesJson);
                }

                if (rules.ContainsKey(i_RuleKey))
                {
                    PredictionRule activeRule = rules[i_RuleKey];
                    activeRule.BasePoints = (int)i_Points;

                    string response = $"✅ **Rule Updated!** `{i_RuleKey}` now awards `{i_Points}` points for a hit.";

                    if (activeRule.IsArrayInput)
                    {
                        if (i_MaxSelections.HasValue)
                        {
                            activeRule.MaxSelections = (int)i_MaxSelections.Value;
                            response += $"\n🔹 **Max Selections:** `{i_MaxSelections.Value}`";
                        }

                        if (i_PenaltyPoints.HasValue)
                        {
                            activeRule.PenaltyPoints = (int)i_PenaltyPoints.Value;
                            response += $"\n⚠️ **Penalty per Miss:** `-{i_PenaltyPoints.Value}` points";
                        }
                    }
                    else if (i_MaxSelections != null || i_PenaltyPoints != null)
                    {
                        response += "\n*(Note: Limits and Penalties were ignored because this rule only allows a single exact answer).*";
                    }

                    server.PredictionRulesJson = JsonConvert.SerializeObject(rules);
                    await db.SaveChangesAsync();

                    return response;
                }
                else
                {
                    return "❌ Rule not found in the server data.";
                }
            }
        }

        public static async Task<string> AddServerTeamAsync(ulong i_ServerId, int i_TeamId, string i_TeamName)
        {
            using (var db = new CalcioDbContext())
            {
                var server = await db.Servers.FirstOrDefaultAsync(s => s.ServerId == i_ServerId);
                if (server == null)
                {
                    server = new DbServer { ServerId = i_ServerId };
                    db.Servers.Add(server);
                }

                bool alreadyTracking = await db.ServerTeams.AnyAsync(st => st.ServerId == i_ServerId && st.TeamId == i_TeamId);
                if (alreadyTracking)
                {
                    return $"⚠️ This server is already tracking **{i_TeamName}**!";
                }

                db.ServerTeams.Add(new DbServerTeam
                {
                    ServerId = i_ServerId,
                    TeamId = i_TeamId
                });

                await db.SaveChangesAsync();
                return $"✅ **{i_TeamName}** has been set! The bot will now track matches for this team.";
            }
        }

        public static async Task<string> RemoveServerTeamAsync(ulong i_ServerId, int i_TeamId, string i_TeamName)
        {
            using (var db = new CalcioDbContext())
            {
                var trackedTeam = await db.ServerTeams.FirstOrDefaultAsync(st => st.ServerId == i_ServerId && st.TeamId == i_TeamId);

                if (trackedTeam != null)
                {
                    db.ServerTeams.Remove(trackedTeam);
                    await db.SaveChangesAsync();
                    return $"🗑️ **{i_TeamName}** has been removed from tracking.";
                }
                else
                {
                    return "⚠️ This team is not currently in the server's tracked list.";
                }
            }
        }
    }
}