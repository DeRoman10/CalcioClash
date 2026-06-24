using System.Threading.Tasks;
using DSharpPlus.CommandsNext;
using DSharpPlus.CommandsNext.Attributes;
using DSharpPlus.Entities;

namespace CalcioClash.commands
{
    public class HelpPrefix : BaseCommandModule
    {
        [Command("help")]
        [Description("Displays all available CalcioClash commands.")]
        public async Task HelpAsync(CommandContext i_Context)
        {
            var embed = new DiscordEmbedBuilder()
                .WithTitle("📋 CalcioClash Command Center")
                .WithColor(DiscordColor.CornflowerBlue)
                .WithDescription("Welcome to CalcioClash! Here is everything you can do:")

                .AddField("🎮 Player Commands",
                          "`/predict` - Place or edit your prediction for a match\n" +
                          "`/profile` or `!profile` - View your personal betting stats\n" +
                          "`/leaderboard` or `!leaderboard` - View the server standings\n" +
                          "`/head_to_head` - Compare your stats against an opponent\n" +
                          "`/match_info` - Check live scores and injury/suspension reports\n" +
                          "`!serverRules` - View how points are awarded in this server")

                .AddField("⚙️ Admin Setup",
                          "`/set_prediction_channel_here` - Set the prediction zone\n" +
                          "`/set_leaderboard_channel_here` - Set where leaderboards post")

                .AddField("🛠️ Admin Management",
                          "`/set_server_team` - Add a tracked club to the server\n" +
                          "`/set_server_league` - Add all clubs from an entire league for this server to predict\n" +
                          "`/remove_server_team` - Remove a tracked club\n" +
                          "`/show_server_team` - View all currently tracked clubs\n" +
                          "`/config_rule` - Change points and penalties for predictions\n" +
                          "`/archive_and_reset` - Save the leaderboard and reset to 0\n" +
                          "`!reset_leaderboard` - Wipe all scores back to 0")

                .WithFooter("CalcioClash Bot", i_Context.Client.CurrentUser.AvatarUrl)
                .WithTimestamp(System.DateTime.UtcNow);

            await i_Context.RespondAsync(embed);
        }
    }
}