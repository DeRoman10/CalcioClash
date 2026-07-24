using CalcioClash.logic;
using DSharpPlus;
using DSharpPlus.CommandsNext;
using DSharpPlus.CommandsNext.Attributes;
using DSharpPlus.Entities;
using DSharpPlus.SlashCommands;
using DSharpPlus.SlashCommands.Attributes;
using System.Threading.Tasks;

namespace CalcioClash.commands
{
    public class ResetLeaderboardSlash : ApplicationCommandModule
    {
        [SlashCommand("reset_leaderboard", "Resets all scores to 0.")]
        [SlashRequirePermissions(Permissions.Administrator)]
        public async Task ResetLeaderboardSlashAsync(InteractionContext ctx)
        {
            await ctx.CreateResponseAsync(InteractionResponseType.DeferredChannelMessageWithSource);
            string response = await AdminLogic.ResetLeaderboardAsync(ctx.Guild.Id);
            await ctx.EditResponseAsync(new DiscordWebhookBuilder().WithContent(response));
        }
    }
}