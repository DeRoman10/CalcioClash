using System.Collections.Generic;
using System.Threading.Tasks;
using DSharpPlus;
using DSharpPlus.Entities;
using DSharpPlus.SlashCommands;
using DSharpPlus.Interactivity.Extensions;
using DSharpPlus.Interactivity;
using CalcioClash.logic; // Link to your Logic folder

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

        [SlashCommand("leaderboard", "Displays the current CalcioClash prediction standings.")]
        public async Task ServerLeaderboardSlash(InteractionContext i_Context)
        {
            // 1. Ask the exact same logic class to generate the pages
            List<Page> generatedPages = LeaderboardLogic.GeneratePages(i_Context.Guild.Members.Values, i_Context.User);

            // 2. Send the result to Discord
            await SendLeaderboardAsync(i_Context, generatedPages);
        }
    }
}