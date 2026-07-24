using System.Threading.Tasks;
using CalcioClash.logic;
using DSharpPlus.CommandsNext;
using DSharpPlus.CommandsNext.Attributes;
using DSharpPlus.Entities;

namespace CalcioClash.commands
{
    public class ProfilePrefix : BaseCommandModule
    {
        [Command("profile")]
        [Description("View your personal betting profile and stats.")]
        public async Task ProfileAsync(CommandContext i_Context)
        {
            var result = await Profile.GenerateProfileEmbedAsync(i_Context.Guild.Id, i_Context.User);

            if (result.ErrorMessage != null)
            {
                await i_Context.RespondAsync(result.ErrorMessage);
            }
            else
            {
                await i_Context.RespondAsync(embed: result.Embed);
            }
        }
    }
}