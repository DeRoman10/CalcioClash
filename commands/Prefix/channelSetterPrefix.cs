using System.Threading.Tasks;
using CalcioClash.data;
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

            if (!Program.Servers.ContainsKey(serverId))
            {
                Program.Servers.Add(serverId, new ServerData { ServerId = serverId });
            }

            Program.Servers[serverId].PredictionChannelId = currentChannelId;
            Program.SaveDatabase();

            await i_Context.RespondAsync($"✅ Prediction channel successfully set to {i_Context.Channel.Mention}!");
        }

        [Command("setLeaderboardChannel")]
        [Description("ADMIN ONLY: Sets the CURRENT channel for Top 10 rankings.")]
        [RequireUserPermissions(Permissions.Administrator)]
        public async Task SetLeaderboardChannelAsync(CommandContext i_Context)
        {
            ulong serverId = i_Context.Guild.Id;
            ulong currentChannelId = i_Context.Channel.Id;

            if (!Program.Servers.ContainsKey(serverId))
            {
                Program.Servers.Add(serverId, new ServerData { ServerId = serverId });
            }

            Program.Servers[serverId].LeaderboardChannelId = currentChannelId;
            Program.SaveDatabase();

            await i_Context.RespondAsync($"🏆 Leaderboard channel successfully set to {i_Context.Channel.Mention}!");
        }

        [Command("setUpdatesChannel")]
        [Description("ADMIN ONLY: Sets the CURRENT channel for bot announcements.")]
        [RequireUserPermissions(Permissions.Administrator)]
        public async Task SetUpdatesChannelAsync(CommandContext i_Context)
        {
            ulong serverId = i_Context.Guild.Id;
            ulong currentChannelId = i_Context.Channel.Id;

            if (!Program.Servers.ContainsKey(serverId))
            {
                Program.Servers.Add(serverId, new ServerData { ServerId = serverId });
            }

            Program.Servers[serverId].BotUpdatesChannelId = currentChannelId;
            Program.SaveDatabase();

            await i_Context.RespondAsync($"📢 Bot updates channel successfully set to {i_Context.Channel.Mention}!");
        }
    }
}