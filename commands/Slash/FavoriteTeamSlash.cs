using System.Collections.Generic;
using System.Threading.Tasks;
using CalcioClash.data;
using DSharpPlus;
using DSharpPlus.Entities;
using DSharpPlus.SlashCommands;
using DSharpPlus.SlashCommands.Attributes;

namespace CalcioClash.commands
{
    public class FavoriteTeamSlash : ApplicationCommandModule
    {
        [SlashCommand("set_server_team", "ADMIN ONLY: Adds a football club for this entire server to predict.")]
        [SlashRequirePermissions(Permissions.Administrator)]
        public async Task SetServerFavoriteTeam(InteractionContext i_Context,
                    [Autocomplete(typeof(TeamAutocompleteProvider))]
            [Option("team", "Start typing the team name...")] string i_TeamId)
        {
            await i_Context.CreateResponseAsync(InteractionResponseType.DeferredChannelMessageWithSource);

            if (!int.TryParse(i_TeamId, out int teamId))
            {
                await i_Context.EditResponseAsync(new DiscordWebhookBuilder().WithContent("❌ Invalid team selection. Please choose a team from the dropdown list."));
                return;
            }

            Team targetTeam = null;
            foreach (Team team in Program.Matches.CachedTeams.Values)
            {
                if (team.Id == teamId)
                {
                    targetTeam = team;
                    break;
                }
            }

            if (targetTeam == null)
            {
                await i_Context.EditResponseAsync(new DiscordWebhookBuilder().WithContent("❌ This team is not loaded in the bot's current league database."));
                return;
            }

            ulong serverId = i_Context.Guild.Id;
            if (!Program.Servers.ContainsKey(serverId))
            {
                Program.Servers.Add(serverId, new ServerData { ServerId = serverId });
            }
            ServerData activeServer = Program.Servers[serverId];

            if (activeServer.FavoriteTeams.Contains(targetTeam.Id))
            {
                await i_Context.EditResponseAsync(new DiscordWebhookBuilder().WithContent($"⚠️ This server is already tracking **{targetTeam.Name}**!"));
                return;
            }
            activeServer.FavoriteTeams.Add(targetTeam.Id);
            Program.SaveDatabase();

            await i_Context.EditResponseAsync(new DiscordWebhookBuilder().WithContent($"✅ **{targetTeam.Name}** has been set! The bot will now track matches for this team."));

        }

        [SlashCommand("remove_server_team", "ADMIN ONLY: Stops tracking a specific football club.")]
        [SlashRequirePermissions(Permissions.Administrator)]
        public async Task RemoveServerFavoriteTeam(InteractionContext i_Context,
                    [Autocomplete(typeof(TeamAutocompleteProvider))]
            [Option("team", "Start typing the team name...")] string i_TeamId)
        {
            await i_Context.CreateResponseAsync(InteractionResponseType.DeferredChannelMessageWithSource);

            ulong serverId = i_Context.Guild.Id;
            if (!Program.Servers.ContainsKey(serverId) || Program.Servers[serverId].FavoriteTeams.Count == 0)
            {
                await i_Context.EditResponseAsync(new DiscordWebhookBuilder().WithContent("⚠️ This server isn't tracking any teams yet."));
                return;
            }

            if (!int.TryParse(i_TeamId, out int teamIdToRemove))
            {
                await i_Context.EditResponseAsync(new DiscordWebhookBuilder().WithContent("❌ Invalid team selection."));
                return;
            }

            ServerData activeServer = Program.Servers[serverId];

            if (activeServer.FavoriteTeams.Contains(teamIdToRemove))
            {
                activeServer.FavoriteTeams.Remove(teamIdToRemove);
                Program.SaveDatabase();

                string teamName = "The selected team";

                // FIXED: Pointing to Program.Matches
                foreach (Team team in Program.Matches.CachedTeams.Values)
                {
                    if (team.Id == teamIdToRemove)
                    {
                        teamName = team.Name;
                        break;
                    }
                }

                await i_Context.EditResponseAsync(new DiscordWebhookBuilder().WithContent($"🗑️ **{teamName}** has been removed from tracking."));
            }
            else
            {
                await i_Context.EditResponseAsync(new DiscordWebhookBuilder().WithContent("⚠️ This team is not currently in the server's tracked list."));
            }
        }

        [SlashCommand("show_server_team", "Displays the favorite football clubs saved for this server.")]
        public async Task ShowServerTeamAsync(InteractionContext i_Context)
        {
            await i_Context.CreateResponseAsync(InteractionResponseType.DeferredChannelMessageWithSource);

            ulong serverId = i_Context.Guild.Id;
            string botAvatarUrl = i_Context.Client.CurrentUser.AvatarUrl;

            if (!Program.Servers.ContainsKey(serverId) || Program.Servers[serverId].FavoriteTeams.Count == 0)
            {
                DiscordEmbed emptyEmbed = BuildFavoriteTeamEmbed(null, botAvatarUrl, null);
                await i_Context.EditResponseAsync(new DiscordWebhookBuilder().AddEmbed(emptyEmbed));
                return;
            }

            ServerData activeServer = Program.Servers[serverId];
            List<string> teamNamesList = new List<string>();
            string primaryTeamLogo = null;

            foreach (int storedTeamId in activeServer.FavoriteTeams)
            {
                // FIXED: Pointing to Program.Matches
                foreach (Team cacheTeam in Program.Matches.CachedTeams.Values)
                {
                    if (cacheTeam.Id == storedTeamId)
                    {
                        teamNamesList.Add(cacheTeam.Name);
                        if (primaryTeamLogo == null)
                        {
                            primaryTeamLogo = cacheTeam.LogoUrl;
                        }
                        break;
                    }
                }
            }

            string visualTeamsList = string.Join(", ", teamNamesList);

            DiscordEmbed filledEmbed = BuildFavoriteTeamEmbed(visualTeamsList, botAvatarUrl, primaryTeamLogo);

            await i_Context.EditResponseAsync(new DiscordWebhookBuilder().AddEmbed(filledEmbed));
        }

        private DiscordEmbed BuildFavoriteTeamEmbed(string i_TrackedTeams, string i_BotAvatarUrl, string i_ThumbnailUrl)
        {
            var embedBuilder = new DiscordEmbedBuilder()
                .WithColor(new DiscordColor("#00a2e8"))
                .WithFooter("CalcioClash Bot", i_BotAvatarUrl);

            if (!string.IsNullOrEmpty(i_TrackedTeams))
            {
                embedBuilder.WithTitle("Server Tracked Clubs")
                            .WithDescription($"This server breathes and bleeds:\n**{i_TrackedTeams}**");

                if (!string.IsNullOrEmpty(i_ThumbnailUrl))
                {
                    embedBuilder.WithThumbnail(i_ThumbnailUrl);
                }
            }
            else
            {
                embedBuilder.WithTitle("No Favorite Club Set")
                            .WithDescription("This server hasn't pledged its allegiance to a club yet!\nUse `/set_server_team` to set one.");
            }

            return embedBuilder.Build();
        }
    }
}