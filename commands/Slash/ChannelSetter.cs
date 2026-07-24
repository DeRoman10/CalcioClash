using System.Threading.Tasks;
using CalcioClash.database;
using DSharpPlus;
using DSharpPlus.Entities;
using DSharpPlus.SlashCommands;
using DSharpPlus.SlashCommands.Attributes;

namespace CalcioClash.commands
{
    public class ChannelSetupSlash : ApplicationCommandModule
    {
        [SlashCommand("set_prediction_channel_here", "ADMIN ONLY: Sets the CURRENT channel for user predictions.")]
        [SlashRequirePermissions(Permissions.Administrator)]
        public async Task SetPredictionChannelHereAsync(InteractionContext i_Context)
        {
            await i_Context.CreateResponseAsync(InteractionResponseType.DeferredChannelMessageWithSource);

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

            await i_Context.EditResponseAsync(new DiscordWebhookBuilder().WithContent($"✅ Prediction channel successfully set to <#{currentChannelId}>!"));
        }

        [SlashCommand("set_leaderboard_channel_here", "ADMIN ONLY: Sets the CURRENT channel for updated leaderboard rankings.")]
        [SlashRequirePermissions(Permissions.Administrator)]
        public async Task SetLeaderboardChannelHereAsync(InteractionContext i_Context)
        {
            await i_Context.CreateResponseAsync(InteractionResponseType.DeferredChannelMessageWithSource);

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

            await i_Context.EditResponseAsync(new DiscordWebhookBuilder().WithContent($"🏆 Leaderboard channel successfully set to <#{currentChannelId}>!"));
        }
    }
}