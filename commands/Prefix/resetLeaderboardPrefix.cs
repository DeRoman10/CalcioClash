using System.Threading.Tasks;
using CalcioClash.logic;
using DSharpPlus;
using DSharpPlus.CommandsNext;
using DSharpPlus.CommandsNext.Attributes;

namespace CalcioClash.commands
{
    public class ResetLeaderboardPrefix : BaseCommandModule
    {
        [Command("reset_leaderboard")]
        [Description("Resets all scores to 0.")]
        [RequirePermissions(Permissions.Administrator)]
        public async Task ResetLeaderboardPrefixAsync(CommandContext ctx)
        {
            string response = await AdminLogic.ResetLeaderboardAsync(ctx.Guild.Id);
            await ctx.RespondAsync(response);
        }
    }
}