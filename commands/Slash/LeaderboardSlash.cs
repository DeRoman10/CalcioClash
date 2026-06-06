using System.Collections.Generic;
using System.Threading.Tasks;
using CalcioClash.logic; // Link to your Logic folder
using DSharpPlus;
using DSharpPlus.Entities;
using DSharpPlus.Interactivity;
using DSharpPlus.Interactivity.Extensions;
using DSharpPlus.SlashCommands;
using DSharpPlus.SlashCommands.Attributes;

namespace CalcioClash.commands
{
    public class LeaderboardSlash : ApplicationCommandModule
    {
        private async Task SendLeaderboardAsync(InteractionContext i_Context, List<Page> i_LeaderboardPages)
        {
            if (i_LeaderboardPages.Count == 1)
            {
                DiscordInteractionResponseBuilder responseBuilder = new DiscordInteractionResponseBuilder();
                responseBuilder.AddEmbed(i_LeaderboardPages[0].Embed);

                await i_Context.CreateResponseAsync(InteractionResponseType.ChannelMessageWithSource, responseBuilder);
            }
            else
            {
                await i_Context.CreateResponseAsync(InteractionResponseType.DeferredChannelMessageWithSource);

                await i_Context.Channel.SendPaginatedMessageAsync(i_Context.Member, i_LeaderboardPages);

                await i_Context.DeleteResponseAsync();
            }
        }

        [SlashCommand("leaderboard", "ADMIN ONLY: Displays the current CalcioClash prediction standings.")]
        [SlashRequirePermissions(Permissions.Administrator)]
        public async Task ServerLeaderboardSlash(InteractionContext i_Context)
        {
            List<Page> generatedPages = LeaderboardLogic.GeneratePages(i_Context.Guild.Members.Values, i_Context.User);

            await SendLeaderboardAsync(i_Context, generatedPages);
        }
    }
}