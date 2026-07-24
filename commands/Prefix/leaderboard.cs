using System.Collections.Generic;
using System.Threading.Tasks;
using CalcioClash.logic;
using DSharpPlus.CommandsNext;
using DSharpPlus.CommandsNext.Attributes;
using DSharpPlus.Interactivity;
using DSharpPlus.Interactivity.Extensions;

namespace CalcioClash.commands
{
    public class LeaderboardPrefix : BaseCommandModule
    {
        [Command("leaderboard")]
        [Description("Displays the current CalcioClash prediction standings.")]
        public async Task ServerLeaderboard(CommandContext i_Context)
        {
            List<Page> generatedPages = await LeaderboardLogic.GeneratePagesAsync(i_Context.Guild.Id, i_Context.User);

            if (generatedPages.Count == 0)
            {
                await i_Context.RespondAsync("The leaderboard is currently empty. Start predicting to earn points!");
                return;
            }

            if (generatedPages.Count == 1)
            {
                await i_Context.RespondAsync(embed: generatedPages[0].Embed);
            }
            else
            {
                await i_Context.Channel.SendPaginatedMessageAsync(i_Context.Member, generatedPages);
            }
        }
    }
}