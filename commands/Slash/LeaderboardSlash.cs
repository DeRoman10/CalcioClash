using System.Collections.Generic;
using System.Threading.Tasks;
using CalcioClash.logic;
using DSharpPlus;
using DSharpPlus.Entities;
using DSharpPlus.Interactivity;
using DSharpPlus.Interactivity.Extensions;
using DSharpPlus.SlashCommands;

namespace CalcioClash.commands
{
    public class LeaderboardSlash : ApplicationCommandModule
    {
        [SlashCommand("leaderboard", "Displays the current CalcioClash prediction standings.")]
        public async Task ServerLeaderboardSlash(InteractionContext i_Context)
        {
            await i_Context.CreateResponseAsync(InteractionResponseType.DeferredChannelMessageWithSource);

            // Call the async logic layer
            List<Page> generatedPages = await LeaderboardLogic.GeneratePagesAsync(i_Context.Guild.Id, i_Context.User);

            if (generatedPages.Count == 0)
            {
                await i_Context.EditResponseAsync(new DiscordWebhookBuilder().WithContent("The leaderboard is currently empty. Start predicting to earn points!"));
                return;
            }

            if (generatedPages.Count == 1)
            {
                await i_Context.EditResponseAsync(new DiscordWebhookBuilder().AddEmbed(generatedPages[0].Embed));
            }
            else
            {
                // Delete the deferred loading state and use the paginator
                await i_Context.DeleteResponseAsync();
                await i_Context.Channel.SendPaginatedMessageAsync(i_Context.Member, generatedPages);
            }
        }
    }
}