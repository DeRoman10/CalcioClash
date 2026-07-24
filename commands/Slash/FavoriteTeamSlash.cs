using CalcioClash.data;
using CalcioClash.database;
using CalcioClash.logic;
using DSharpPlus;
using DSharpPlus.Entities;
using DSharpPlus.SlashCommands;
using DSharpPlus.SlashCommands.Attributes;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using System.Linq;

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
                await i_Context.EditResponseAsync(new DiscordWebhookBuilder().WithContent("❌ Invalid team selection."));
                return;
            }

            if (!Program.Matches.CachedTeams.TryGetValue(teamId, out Team targetTeam))
            {
                await i_Context.EditResponseAsync(new DiscordWebhookBuilder().WithContent("❌ This team is not loaded in the bot's database."));
                return;
            }

            string response = await AdminLogic.AddServerTeamAsync(i_Context.Guild.Id, teamId, targetTeam.Name);
            await i_Context.EditResponseAsync(new DiscordWebhookBuilder().WithContent(response));
        }

        [SlashCommand("remove_server_team", "ADMIN ONLY: Stops tracking a specific football club.")]
        [SlashRequirePermissions(Permissions.Administrator)]
        public async Task RemoveServerFavoriteTeam(InteractionContext i_Context,
            [Autocomplete(typeof(TeamAutocompleteProvider))]
            [Option("team", "Start typing the team name...")] string i_TeamId)
        {
            await i_Context.CreateResponseAsync(InteractionResponseType.DeferredChannelMessageWithSource);

            if (!int.TryParse(i_TeamId, out int teamIdToRemove))
            {
                await i_Context.EditResponseAsync(new DiscordWebhookBuilder().WithContent("❌ Invalid team selection."));
                return;
            }

            string teamName = Program.Matches.CachedTeams.TryGetValue(teamIdToRemove, out Team team) ? team.Name : "The selected team";

            string response = await AdminLogic.RemoveServerTeamAsync(i_Context.Guild.Id, teamIdToRemove, teamName);
            await i_Context.EditResponseAsync(new DiscordWebhookBuilder().WithContent(response));
        }

        [SlashCommand("show_server_team", "Displays the favorite football clubs saved for this server.")]
        public async Task ShowServerTeamAsync(InteractionContext i_Context)
        {
            await i_Context.CreateResponseAsync(InteractionResponseType.DeferredChannelMessageWithSource);

            ulong serverId = i_Context.Guild.Id;
            string botAvatarUrl = i_Context.Client.CurrentUser.AvatarUrl;

            using (var db = new CalcioDbContext())
            {
                var trackedTeams = await db.ServerTeams.Where(st => st.ServerId == serverId).ToListAsync();

                if (!trackedTeams.Any())
                {
                    DiscordEmbed emptyEmbed = BuildFavoriteTeamEmbed(null, botAvatarUrl, null);
                    await i_Context.EditResponseAsync(new DiscordWebhookBuilder().AddEmbed(emptyEmbed));
                    return;
                }

                List<string> teamNamesList = new List<string>();
                string primaryTeamLogo = null;

                foreach (var storedTeam in trackedTeams)
                {
                    if (Program.Matches.CachedTeams.TryGetValue(storedTeam.TeamId, out Team cacheTeam))
                    {
                        teamNamesList.Add(cacheTeam.Name);
                        if (primaryTeamLogo == null)
                        {
                            primaryTeamLogo = cacheTeam.LogoUrl;
                        }
                    }
                }

                string visualTeamsList = string.Join(", ", teamNamesList);

                DiscordEmbed filledEmbed = BuildFavoriteTeamEmbed(visualTeamsList, botAvatarUrl, primaryTeamLogo);

                await i_Context.EditResponseAsync(new DiscordWebhookBuilder().AddEmbed(filledEmbed));
            }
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