using System.Threading.Tasks;
using CalcioClash.data;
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

            await ctx.CreateResponseAsync(InteractionResponseType.ChannelMessageWithSource,
                new DiscordInteractionResponseBuilder().WithContent(rulesText));
        }
    }
}