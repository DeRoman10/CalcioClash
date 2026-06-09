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

        [SlashCommand("leaderboard"," Displays the current CalcioClash prediction standings.")]
        public async Task ServerLeaderboardSlash(InteractionContext i_Context)
        {
            ulong serverId = i_Context.Guild.Id;

            if (!Program.Servers.ContainsKey(serverId))
            {
                await i_Context.CreateResponseAsync(InteractionResponseType.ChannelMessageWithSource,
                    new DiscordInteractionResponseBuilder().WithContent("⚠️ No data found. Make sure the bot is set up in this server first!"));
                return;
            }

            data.ServerData thisServerData = Program.Servers[serverId];

            List<Page> generatedPages = LeaderboardLogic.GeneratePages(thisServerData, i_Context.User);
            if (generatedPages.Count == 0)
            {
                await i_Context.CreateResponseAsync(InteractionResponseType.ChannelMessageWithSource,
                    new DiscordInteractionResponseBuilder().WithContent("The leaderboard is currently empty. Start predicting to earn points!"));
                return;
            }
            await SendLeaderboardAsync(i_Context, generatedPages);
        }
    }
}