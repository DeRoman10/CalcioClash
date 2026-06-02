using System;
using System.IO;
using System.Threading.Tasks;
using CalcioClash.data;
using DSharpPlus;
using DSharpPlus.Entities;
using DSharpPlus.SlashCommands;
using DSharpPlus.SlashCommands.Attributes; // Required for Slash Admin Permissions
using Newtonsoft.Json.Linq;


namespace CalcioClash.commands
{
    public class FavoriteTeamSlash : ApplicationCommandModule
    {
        [SlashCommand("set_server_team", "ADMIN ONLY: Adds a football club for this entire server to predict.")]
        [SlashRequirePermissions(Permissions.Administrator)]
        public async Task SetServerFavoriteTeam(InteractionContext i_Context,
                    [Autocomplete(typeof(TeamAutocompleteProvider))]
            [Option("team", "Start typing the team name...")] string i_TeamName)
        {
            await i_Context.CreateResponseAsync(InteractionResponseType.DeferredChannelMessageWithSource);

            bool isValidTeam = false;
            foreach (string validTeam in Program.Api.CachedTeamNames)
            {
                if (validTeam.ToLower() == i_TeamName.ToLower())
                {
                    isValidTeam = true;
                    i_TeamName = validTeam;
                    break;
                }
            }

            if (!isValidTeam)
            {
                await i_Context.EditResponseAsync(new DiscordWebhookBuilder().WithContent($"❌ **{i_TeamName}** is not a valid team. Please ensure it is spelled correctly and exists in the current match database."));
                return;
            }

            ulong serverId = i_Context.Guild.Id;
            if (!Program.Servers.ContainsKey(serverId))
            {
                Program.Servers.Add(serverId, new ServerData { ServerId = serverId });
            }
            ServerData activeServer = Program.Servers[serverId];

            bool isAlreadyTracking = false;
            foreach (string team in activeServer.FavoriteTeams)
            {
                if (team.ToLower() == i_TeamName.ToLower())
                {
                    isAlreadyTracking = true;
                    break;
                }
            }

            if (isAlreadyTracking)
            {
                await i_Context.EditResponseAsync(new DiscordWebhookBuilder().WithContent($"⚠️ This server is already tracking **{i_TeamName}**!"));
                return;
            }

            activeServer.FavoriteTeams.Add(i_TeamName);
            Program.SaveDatabase();

            await i_Context.EditResponseAsync(new DiscordWebhookBuilder().WithContent($"✅ **{i_TeamName}** has been set! The bot will now track matches for this team."));
        }

        [SlashCommand("remove_server_team", "ADMIN ONLY: Stops tracking a specific football club.")]
        [SlashRequirePermissions(Permissions.Administrator)]
        public async Task RemoveServerFavoriteTeam(InteractionContext i_Context,
                    [Autocomplete(typeof(TeamAutocompleteProvider))]
            [Option("team", "Start typing the team name...")] string i_TeamName)
        {
            await i_Context.CreateResponseAsync(InteractionResponseType.DeferredChannelMessageWithSource);

            ulong serverId = i_Context.Guild.Id;
            if (!Program.Servers.ContainsKey(serverId))
            {
                Program.Servers.Add(serverId, new ServerData { ServerId = serverId });
            }
            ServerData activeServer = Program.Servers[serverId];

            string teamToRemove = null;
            foreach (string team in activeServer.FavoriteTeams)
            {
                if (team.ToLower() == i_TeamName.ToLower())
                {
                    teamToRemove = team;
                    break;
                }
            }

            if (teamToRemove != null)
            {
                activeServer.FavoriteTeams.Remove(teamToRemove);
                Program.SaveDatabase();

                await i_Context.EditResponseAsync(new DiscordWebhookBuilder().WithContent($" **{teamToRemove}** has been removed."));
            }
            else
            {
                await i_Context.EditResponseAsync(new DiscordWebhookBuilder().WithContent($" **{i_TeamName}** is not currently in the server's tracked list."));
            }
        }

        [SlashCommand("show_server_team", "ADMIN ONLY: Displays the favorite football club saved for this server.")]
        [SlashRequirePermissions(Permissions.Administrator)]
        public async Task ShowServerTeamAsync(InteractionContext i_Context)
        {
            await i_Context.CreateResponseAsync(InteractionResponseType.DeferredChannelMessageWithSource);

            try
            {
                string guildIdStr = i_Context.Guild.Id.ToString();
                string favoriteTeam = GetFavoriteTeamFromDatabase(guildIdStr);

                string botAvatarUrl = i_Context.Client.CurrentUser.AvatarUrl;
                DiscordEmbed embed = BuildFavoriteTeamEmbed(favoriteTeam, botAvatarUrl);

                await i_Context.EditResponseAsync(new DiscordWebhookBuilder().AddEmbed(embed));
            }
            catch (Exception ex)
            {
                await i_Context.EditResponseAsync(new DiscordWebhookBuilder()
                    .WithContent($" Failed to process request: {ex.Message}"));
            }
        }

        private string GetFavoriteTeamFromDatabase(string i_GuildId)
        {
            string databasePath = "calcioclash_database.json";

            if (!File.Exists(databasePath))
            {
                return null;
            }

            try
            {
                string jsonContent = File.ReadAllText(databasePath);
                JObject dbObject = JObject.Parse(jsonContent);

                var serverData = dbObject[i_GuildId];

                if (serverData != null && serverData["FavoriteTeams"] != null)
                {
                    var teamsArray = serverData["FavoriteTeams"] as JArray;

                    if (teamsArray != null && teamsArray.Count > 0)
                    {
                        return string.Join(", ", teamsArray.Values<string>());
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error reading database: {ex.Message}");
            }

            return null;
        }

        private DiscordEmbed BuildFavoriteTeamEmbed(string i_FavoriteTeam, string i_BotAvatarUrl)
        {
            var embedBuilder = new DiscordEmbedBuilder()
                .WithColor(new DiscordColor("#00a2e8"))
                .WithFooter("CalcioClash Bot", i_BotAvatarUrl);

            if (!string.IsNullOrEmpty(i_FavoriteTeam))
            {
                embedBuilder.WithTitle("Server Favorite Club")
                            .WithDescription($"This server breathes and bleeds **{i_FavoriteTeam}**!")
                            .WithThumbnail("https://v3.football.api-sports.io/teams/id_placeholder.png");
            }
            else
            {
                embedBuilder.WithTitle(" No Favorite Club Set")
                            .WithDescription("This server hasn't pledged its allegiance to a club yet!\nUse `/set_server_team` to set one.");
            }

            return embedBuilder.Build();
        }
    }
}
