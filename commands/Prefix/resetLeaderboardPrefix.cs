using System.Threading.Tasks;
using CalcioClash.data;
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
            ServerData serverData = Program.Servers[ctx.Guild.Id];
            foreach (var user in serverData.ServerUsers.Values)
            {
                user.Score = 0;
                user.ExactScoresGuessed = 0;
                user.MatchPredictions.Clear();
            }
            Program.SaveDatabase();

            await ctx.RespondAsync("✅ Leaderboard has been reset to 0!");
        }
    }
}