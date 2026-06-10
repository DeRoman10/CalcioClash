using System.Threading.Tasks;
using CalcioClash.data;
using DSharpPlus;
using DSharpPlus.Entities;
using DSharpPlus.SlashCommands;
using DSharpPlus.SlashCommands.Attributes;

namespace CalcioClash.commands
{
    public class AdminConfigSlash : ApplicationCommandModule
    {
        [SlashCommand("config_rule", "Admin only: Change the points, limits, and penalties for a prediction rule.")]
        [SlashRequirePermissions(Permissions.Administrator)]
        public async Task ConfigRuleAsync(InteractionContext i_Context,

            [Choice("Exact Score", "ExactScore")]
            [Choice("Right Result", "RightResult")]
            [Choice("Goalscorer", "Goalscorer")]
            [Choice("Assister", "Assister")]
            [Choice("MVP", "MVP")]
            [Choice("Yellow Cards", "YellowCards")]
            [Choice("Red Cards", "RedCards")]
            [Choice("Corners", "Corners")]
            [Option("rule", "Which rule to edit")] string i_RuleKey,

            [Option("points", "Points awarded for a correct prediction")] long i_Points,
            [Option("max_selections", "Max allowed picks (only for Goalscorer/Assister)")] long? i_MaxSelections = null,

            [Option("penalty_points", "Points lost for an incorrect pick (only for arrays)")] long? i_PenaltyPoints = null)
        {
            if (i_Points < 0 || (i_PenaltyPoints.HasValue && i_PenaltyPoints.Value < 0))
            {
                await i_Context.CreateResponseAsync(InteractionResponseType.ChannelMessageWithSource,
                    new DiscordInteractionResponseBuilder().WithContent("❌ Invalid Input: Points and penalties cannot be negative!").AsEphemeral(true));
                return;
            }

            ulong serverId = i_Context.Guild.Id;

            if (!Program.Servers.ContainsKey(serverId))
            {
                await i_Context.CreateResponseAsync(InteractionResponseType.ChannelMessageWithSource,
                    new DiscordInteractionResponseBuilder().WithContent("⚠️ This server hasn't been set up yet!").AsEphemeral(true));
                return;
            }

            ServerData serverData = Program.Servers[serverId];

            if (serverData.PredictionRules.ContainsKey(i_RuleKey))
            {
                PredictionRule activeRule = serverData.PredictionRules[i_RuleKey];

                activeRule.BasePoints = (int)i_Points;

                string response = $"✅ **Rule Updated!** `{i_RuleKey}` now awards `{i_Points}` points for a hit.";

                if (activeRule.IsArrayInput)
                {
                    if (i_MaxSelections != null)
                    {
                        activeRule.MaxSelections = (int)i_MaxSelections;
                        response += $"\n **Max Selections:** `{i_MaxSelections}`";
                    }

                    if (i_PenaltyPoints != null)
                    {
                        activeRule.PenaltyPoints = (int)i_PenaltyPoints;
                        response += $"\n⚠️ **Penalty per Miss:** `-{i_PenaltyPoints}` points";
                    }
                }
                else if (i_MaxSelections != null || i_PenaltyPoints != null)
                {
                    response += "\n*(Note: Limits and Penalties were ignored because this rule only allows a single exact answer).*";
                }

                Program.SaveDatabase();

                await i_Context.CreateResponseAsync(InteractionResponseType.ChannelMessageWithSource,
                    new DiscordInteractionResponseBuilder().WithContent(response));
            }
            else
            {
                await i_Context.CreateResponseAsync(InteractionResponseType.ChannelMessageWithSource,
                    new DiscordInteractionResponseBuilder().WithContent("❌ Rule not found in the server data.").AsEphemeral(true));
            }
        }
    }
}