using System.Threading.Tasks;
using CalcioClash.logic;
using DSharpPlus;
using DSharpPlus.Entities;
using DSharpPlus.SlashCommands;

namespace CalcioClash.commands
{
    public class HeadToHeadSlash : ApplicationCommandModule
    {
        [SlashCommand("head_to_head", "Compare your prediction stats against another user!")]
        public async Task HeadToHeadAsync(InteractionContext i_Context,
            [Option("opponent", "The user to challenge")] DiscordUser i_Opponent)
        {
            // Acknowledge the command immediately while we query the DB
            await i_Context.CreateResponseAsync(InteractionResponseType.DeferredChannelMessageWithSource);

            // Call the async database logic
            var result = await HeadToHeadLogic.GenerateHeadToHeadEmbedAsync(i_Context.Guild.Id, i_Context.User, i_Opponent);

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