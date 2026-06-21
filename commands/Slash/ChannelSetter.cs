using System.Threading.Tasks;
using CalcioClash.data;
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

            lock (Program.Servers)
            {
                if (!Program.Servers.ContainsKey(serverId))
                {
                    Program.Servers.Add(serverId, new ServerData { ServerId = serverId });
                }
            }

            Program.Servers[serverId].PredictionChannelId = currentChannelId;
            Program.SaveDatabase();

            await i_Context.EditResponseAsync(new DiscordWebhookBuilder().WithContent($"✅ Prediction channel successfully set to {i_Context.Channel.Mention}!"));
        }

        [SlashCommand("set_leaderboard_channel_here", "ADMIN ONLY: Sets the CURRENT channel for updated leaderboard rankings.")]
        [SlashRequirePermissions(Permissions.Administrator)]
        public async Task SetLeaderboardChannelHereAsync(InteractionContext i_Context)
        {
            await i_Context.CreateResponseAsync(InteractionResponseType.DeferredChannelMessageWithSource);

            ulong serverId = i_Context.Guild.Id;
            ulong currentChannelId = i_Context.Channel.Id;

            lock (Program.Servers)
            {
                if (!Program.Servers.ContainsKey(serverId))
                {
                    Program.Servers.Add(serverId, new ServerData { ServerId = serverId });
                }
            }

            Program.Servers[serverId].LeaderboardChannelId = currentChannelId;
            Program.SaveDatabase();

            await i_Context.EditResponseAsync(new DiscordWebhookBuilder().WithContent($"🏆 Leaderboard channel successfully set to {i_Context.Channel.Mention}!"));
        }

        [SlashCommand("set_updates_channel_here", "ADMIN ONLY: Sets the CURRENT channel for bot announcements.")]
        [SlashRequirePermissions(Permissions.Administrator)]
        public async Task SetUpdatesChannelHereAsync(InteractionContext i_Context)
        {
            await i_Context.CreateResponseAsync(InteractionResponseType.DeferredChannelMessageWithSource);

            ulong serverId = i_Context.Guild.Id;
            ulong currentChannelId = i_Context.Channel.Id;

            lock (Program.Servers)
            {
                if (!Program.Servers.ContainsKey(serverId))
                {
                    Program.Servers.Add(serverId, new ServerData { ServerId = serverId });
                }
            }

            Program.Servers[serverId].BotUpdatesChannelId = currentChannelId;
            Program.SaveDatabase();

            await i_Context.EditResponseAsync(new DiscordWebhookBuilder().WithContent($"📢 Bot updates channel successfully set to {i_Context.Channel.Mention}!"));
        }
    }
}