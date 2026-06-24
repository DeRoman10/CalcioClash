using System.Threading.Tasks;
using CalcioClash.logic;
using DSharpPlus;
using DSharpPlus.Entities;
using DSharpPlus.SlashCommands;

namespace CalcioClash.commands
{
    public class MatchInfoSlash : ApplicationCommandModule
    {
        [SlashCommand("match_info", "Get live details and injury reports for a match.")]
        public async Task MatchInfoAsync(InteractionContext i_Context,
            [Autocomplete(typeof(MatchAutocompleteProvider))]
            [Option("match", "Select the match")] string i_MatchSelection)
        {
            await i_Context.CreateResponseAsync(InteractionResponseType.DeferredChannelMessageWithSource);

            if (!int.TryParse(i_MatchSelection, out int matchId))
            {
                await i_Context.EditResponseAsync(new DiscordWebhookBuilder().WithContent("❌ Invalid match format."));
                return;
            }

            var result = await MatchInfoLogic.GenerateMatchInfoEmbedAsync(matchId);

            if (result.ErrorMessage != null)
            {
                await i_Context.EditResponseAsync(new DiscordWebhookBuilder().WithContent(result.ErrorMessage));
            }
            else
            {
                await i_Context.EditResponseAsync(new DiscordWebhookBuilder().AddEmbed(result.Embed));
            }
        }
    }
}