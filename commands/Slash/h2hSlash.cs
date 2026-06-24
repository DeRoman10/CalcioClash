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
            var result = HeadToHeadLogic.GenerateHeadToHeadEmbed(i_Context.Guild.Id, i_Context.User, i_Opponent);

            if (result.ErrorMessage != null)
            {
                await i_Context.CreateResponseAsync(InteractionResponseType.ChannelMessageWithSource,
                    new DiscordInteractionResponseBuilder().WithContent(result.ErrorMessage).AsEphemeral(true));
            }
            else
            {
                await i_Context.CreateResponseAsync(InteractionResponseType.ChannelMessageWithSource,
                    new DiscordInteractionResponseBuilder().AddEmbed(result.Embed));
            }
        }
    }
}