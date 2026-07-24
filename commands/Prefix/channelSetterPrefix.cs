using System.Threading.Tasks;
using CalcioClash.database;
using DSharpPlus;
using DSharpPlus.CommandsNext;
using DSharpPlus.CommandsNext.Attributes;

namespace CalcioClash.commands
{
    public class ChannelSetupCommands : BaseCommandModule
    {
        [Command("setPredictionChannel")]
        [Description("ADMIN ONLY: Sets the CURRENT channel for user predictions.")]
        [RequireUserPermissions(Permissions.Administrator)]
        public async Task SetPredictionChannelAsync(CommandContext i_Context)
        {
            ulong serverId = i_Context.Guild.Id;
            ulong currentChannelId = i_Context.Channel.Id;

            using (var db = new CalcioDbContext())
            {
                DbServer server = await db.Servers.FindAsync(serverId);

                if (server == null)
                {
                    server = new DbServer { ServerId = serverId };
                    db.Servers.Add(server);
                }

                server.PredictionChannelId = currentChannelId;
                await db.SaveChangesAsync();
            }

            await i_Context.RespondAsync($"✅ Prediction channel successfully set to {i_Context.Channel.Mention}!");
        }

        [Command("setLeaderboardChannel")]
        [Description("ADMIN ONLY: Sets the CURRENT channel for Top 10 rankings.")]
        [RequireUserPermissions(Permissions.Administrator)]
        public async Task SetLeaderboardChannelAsync(CommandContext i_Context)
        {
            ulong serverId = i_Context.Guild.Id;
            ulong currentChannelId = i_Context.Channel.Id;

            using (var db = new CalcioDbContext())
            {
                DbServer server = await db.Servers.FindAsync(serverId);

                if (server == null)
                {
                    server = new DbServer { ServerId = serverId };
                    db.Servers.Add(server);
                }

                server.LeaderboardChannelId = currentChannelId;
                await db.SaveChangesAsync();
            }

            await i_Context.RespondAsync($"🏆 Leaderboard channel successfully set to {i_Context.Channel.Mention}!");
        }
    }
}