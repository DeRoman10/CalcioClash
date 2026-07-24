using System.Threading.Tasks;
using CalcioClash.logic;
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

            await i_Context.CreateResponseAsync(InteractionResponseType.DeferredChannelMessageWithSource);

            string response = await AdminLogic.UpdateRuleAsync(i_Context.Guild.Id, i_RuleKey, i_Points, i_MaxSelections, i_PenaltyPoints);
            await i_Context.EditResponseAsync(new DiscordWebhookBuilder().WithContent(response));
        }
    }
}