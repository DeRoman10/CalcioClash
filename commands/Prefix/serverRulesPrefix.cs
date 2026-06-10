using System.Threading.Tasks;
using CalcioClash.data;
using DSharpPlus;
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
            ServerData serverData = Program.Servers[ctx.Guild.Id];
            string rulesText = "📜 **Current Server Prediction Rules:**\n\n";

            foreach (var rule in serverData.PredictionRules.Values)
            {
                rulesText += $"🔹 **{rule.RuleName}:** {rule.BasePoints} Points";
                if (rule.IsArrayInput && rule.PenaltyPoints > 0)
                {
                    rulesText += $" (-{rule.PenaltyPoints} Penalty per miss, Max {rule.MaxSelections})";
                }
                rulesText += "\n";
            }

            await ctx.RespondAsync(rulesText);
        }
    }
}