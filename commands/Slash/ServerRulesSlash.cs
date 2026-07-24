using System.Threading.Tasks;
using CalcioClash.logic;
using DSharpPlus;
using DSharpPlus.Entities;
using DSharpPlus.SlashCommands;

namespace CalcioClash.commands
{
    public class ServerRulesSlash : ApplicationCommandModule
    {
[SlashCommand("server_rules", "Displays the server's current prediction points logic.")]
public async Task ShowRulesSlashAsync(InteractionContext ctx)
{
    await ctx.CreateResponseAsync(InteractionResponseType.DeferredChannelMessageWithSource);
    string rulesText = await AdminLogic.GetServerRulesAsync(ctx.Guild.Id);
    await ctx.EditResponseAsync(new DiscordWebhookBuilder().WithContent(rulesText));
}
    }
}