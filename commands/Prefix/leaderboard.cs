using System.Collections.Generic;
using System.Threading.Tasks;
using DSharpPlus.CommandsNext;
using DSharpPlus.CommandsNext.Attributes;
using DSharpPlus.Interactivity.Extensions;
using DSharpPlus.Interactivity;
using CalcioClash.logic;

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
            List<Page> generatedPages = LeaderboardLogic.GeneratePages(i_Context.Guild.Members.Values, i_Context.User);

            await SendLeaderboardAsync(i_Context, generatedPages);
        }
    }
}