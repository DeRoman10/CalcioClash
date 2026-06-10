using System.Threading.Tasks;
using CalcioClash.data;
using DSharpPlus;
using DSharpPlus.Entities;
using DSharpPlus.SlashCommands;
using DSharpPlus.SlashCommands.Attributes;

namespace CalcioClash.commands
{
    public class ResetLeaderboardSlash : ApplicationCommandModule
    {
        [SlashCommand("reset_leaderboard", "Resets all scores to 0.")]
        [SlashRequirePermissions(Permissions.Administrator)]
        public async Task ResetLeaderboardSlashAsync(InteractionContext ctx)
        {
            ServerData serverData = Program.Servers[ctx.Guild.Id];
            foreach (var user in serverData.ServerUsers.Values)
            {
                user.Score = 0;
                user.ExactScoresGuessed = 0;
                user.MatchPredictions.Clear();
            }
            Program.SaveDatabase();

            await ctx.CreateResponseAsync(InteractionResponseType.ChannelMessageWithSource,
                new DiscordInteractionResponseBuilder().WithContent("✅ Leaderboard has been reset to 0!").AsEphemeral(true));
        }
    }
}