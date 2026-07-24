using System.Threading.Tasks;
using CalcioClash.data;
using CalcioClash.database;
using CalcioClash.logic;
using DSharpPlus;
using DSharpPlus.Entities;
using DSharpPlus.SlashCommands;
using DSharpPlus.SlashCommands.Attributes;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json;
using System.IO;
using Microsoft.EntityFrameworkCore;
using System.Linq;

namespace CalcioClash.commands
{
    /*
    public class LeagueTeamSlash : ApplicationCommandModule
    {
       
        [SlashCommand("set_server_league", "ADMIN ONLY: Adds all clubs from a major league for this server to predict.")]
        [SlashRequirePermissions(Permissions.Administrator)]
        public async Task SetServerLeagueAsync(InteractionContext i_Context,
            [Autocomplete(typeof(LeagueAutocompleteProvider))]
            [Option("league", "Start typing the league name...")] string i_LeagueSelection)
        {
            await i_Context.CreateResponseAsync(InteractionResponseType.DeferredChannelMessageWithSource);

            if (!int.TryParse(i_LeagueSelection, out int leagueId))
            {
                await i_Context.EditResponseAsync(new DiscordWebhookBuilder().WithContent("❌ Invalid league selection. Please select an option from the list."));
                return;
            }

            int targetSeason = MatchManager.GetCorrectSeasonForLeague(leagueId);
            string rawJson = await Program.ApiClient.GetRawJsonAsync($"teams?league={leagueId}&season={targetSeason}");

            if (string.IsNullOrEmpty(rawJson))
            {
                await i_Context.EditResponseAsync(new DiscordWebhookBuilder().WithContent("❌ Failed to fetch league data from the API. Check your rate limits."));
                return;
            }

            JObject parsedJson = JObject.Parse(rawJson);
            if (parsedJson["errors"] != null && parsedJson["errors"].HasValues)
            {
                await i_Context.EditResponseAsync(new DiscordWebhookBuilder().WithContent($"❌ API Error: {parsedJson["errors"].ToString(Formatting.None)}"));
                return;
            }

            JToken responseArray = parsedJson["response"];
            if (responseArray == null || !responseArray.HasValues)
            {
                await i_Context.EditResponseAsync(new DiscordWebhookBuilder().WithContent("⚠️ No teams found for this league/season combination."));
                return;
            }

            ulong serverId = i_Context.Guild.Id;
            int addedCount = 0;
            bool cacheUpdated = false;

            using (var db = new CalcioDbContext())
            {
                using (var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable))
                {
                    try
                    {
                        var server = await db.Servers.Include(s => s.TrackedTeams).FirstOrDefaultAsync(s => s.ServerId == serverId);
                        if (server == null)
                        {
                            server = new DbServer { ServerId = serverId };
                            db.Servers.Add(server);
                        }

                        foreach (JToken item in responseArray)
                        {
                            int teamId = (int)item["team"]["id"];
                            string teamName = item["team"]["name"].ToString();
                            string logoUrl = item["team"]["logo"].ToString();

                            if (!Program.Matches.CachedTeams.ContainsKey(teamId))
                            {
                                Program.Matches.CachedTeams[teamId] = new Team
                                {
                                    Id = teamId,
                                    Name = teamName,
                                    LogoUrl = logoUrl
                                };
                                cacheUpdated = true;
                            }

                            if (!server.TrackedTeams.Any(t => t.TeamId == teamId))
                            {
                                server.TrackedTeams.Add(new DbServerTeam { ServerId = serverId, TeamId = teamId });
                                addedCount++;
                            }
                        }

                        await db.SaveChangesAsync();
                        await transaction.CommitAsync();
                    }
                    catch
                    {
                        await transaction.RollbackAsync();
                        throw;
                    }
                }

                if (cacheUpdated)
                {
                    File.WriteAllText("teams_database.json", JsonConvert.SerializeObject(Program.Matches.CachedTeams, Formatting.Indented));
                }

                await i_Context.EditResponseAsync(new DiscordWebhookBuilder().WithContent($"✅ Successfully added **{addedCount}** new teams from the selected league to this server's tracked list!"));
            }
        }
        
       
    }
     */
}