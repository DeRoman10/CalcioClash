using System.Threading.Tasks;
using CalcioClash.logic;
using DSharpPlus;
using DSharpPlus.Entities;
using DSharpPlus.SlashCommands;

namespace CalcioClash.commands
{
    public class ProfileSlash : ApplicationCommandModule
    {
        [SlashCommand("profile", "View your personal betting profile and stats.")]
        public async Task ProfileAsync(InteractionContext i_Context,
            [Option("user", "Optional: View another user's profile")] DiscordUser targetUser = null)
        {
            await i_Context.CreateResponseAsync(InteractionResponseType.DeferredChannelMessageWithSource);

            DiscordUser userToFetch = targetUser ?? i_Context.User;

            // Call the Logic Layer
            var result = await Profile.GenerateProfileEmbedAsync(i_Context.Guild.Id, userToFetch);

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