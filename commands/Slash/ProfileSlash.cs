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
        public async Task ProfileAsync(InteractionContext i_Context)
        {
            var result = Profile.GenerateProfileEmbed(i_Context.Guild.Id, i_Context.User);

            if (result.ErrorMessage != null)
            {
                await i_Context.CreateResponseAsync(InteractionResponseType.ChannelMessageWithSource,
                    new DiscordInteractionResponseBuilder().WithContent(result.ErrorMessage));
            }
            else
            {
                await i_Context.CreateResponseAsync(InteractionResponseType.ChannelMessageWithSource,
                    new DiscordInteractionResponseBuilder().AddEmbed(result.Embed));
            }
        }
    }
}