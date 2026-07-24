using System.Threading.Tasks;
using CalcioClash.logic;
using DSharpPlus.CommandsNext;
using DSharpPlus.CommandsNext.Attributes;

namespace CalcioClash.commands
{
    public class ServerRulesPrefix : BaseCommandModule
    {
        [Command("serverRules")]
        [Description("Displays the server's current prediction points logic.")]
        public async Task ShowRulesPrefixAsync(CommandContext ctx)
        {
            string rulesText = await AdminLogic.GetServerRulesAsync(ctx.Guild.Id);
            await ctx.RespondAsync(rulesText);
        }
    }
}