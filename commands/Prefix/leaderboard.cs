using System.Collections.Generic;
using System.Threading.Tasks;
using CalcioClash.logic;
using DSharpPlus;
using DSharpPlus.CommandsNext;
using DSharpPlus.CommandsNext.Attributes;
using DSharpPlus.Entities;
using DSharpPlus.Interactivity;
using DSharpPlus.Interactivity.Extensions;

namespace CalcioClash.commands
{
    public class LeaderboardPrefix : BaseCommandModule
    {
        private async Task SendLeaderboardAsync(CommandContext i_Context, List<Page> i_LeaderboardPages)
        {
            if (i_LeaderboardPages.Count == 1)
            {
                await i_Context.RespondAsync(embed: i_LeaderboardPages[0].Embed);
            }
            else
            {
                await i_Context.Channel.SendPaginatedMessageAsync(i_Context.Member, i_LeaderboardPages);
            }
        }

        [Command("leaderboard")]
        [Description("Displays the current CalcioClash prediction standings.")]

        public async Task ServerLeaderboard(CommandContext i_Context)
        {
            ulong serverId = i_Context.Guild.Id;

            if (!Program.Servers.ContainsKey(serverId))
            {
                await i_Context.RespondAsync("⚠️ No data found. Make sure the bot is set up in this server first!");
                return;
            }

            data.ServerData thisServerData = Program.Servers[serverId];

            List<Page> generatedPages = LeaderboardLogic.GeneratePages(thisServerData, i_Context.User);

            if (generatedPages.Count == 0)
            {
                await i_Context.RespondAsync("The leaderboard is currently empty. Start predicting to earn points!");
                return;
            }

            // 5. Send it
            await SendLeaderboardAsync(i_Context, generatedPages);
        }
    }
}