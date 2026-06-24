using System.Threading.Tasks;
using CalcioClash.data;
using DSharpPlus;
using DSharpPlus.Entities;
using DSharpPlus.SlashCommands;
using DSharpPlus.SlashCommands.Attributes;

namespace CalcioClash.commands.Slash
{
    public class PredictionChannelLoc : ApplicationCommandModule
    {
        [SlashCommand("set_prediction_channel", "ADMIN ONLY: Set the channel for predictions.")]
        [SlashRequirePermissions(Permissions.Administrator)]
        public async Task SetPredictionChannel(InteractionContext i_Context,
           [Option("channel", "The channel where users will predict")] DiscordChannel i_Channel)
        {
            ulong serverId = i_Context.Guild.Id;

            if (!Program.Servers.ContainsKey(serverId))
            {
                Program.Servers.Add(serverId, new ServerData { ServerId = serverId });
            }

            // Updated to match your new ServerData property
            Program.Servers[serverId].PredictionChannelId = i_Channel.Id;
            Program.SaveDatabase();

            await i_Context.CreateResponseAsync(InteractionResponseType.ChannelMessageWithSource,
            new DiscordInteractionResponseBuilder().WithContent($"✅ Prediction channel set to {i_Channel.Mention}!"));
        }

        [SlashCommand("set_leaderboard_channel", "ADMIN ONLY: Sets the channel for match updates and leaderboards.")]
        [SlashRequirePermissions(Permissions.Administrator)]
        public async Task SetLeaderboardChannel(InteractionContext i_Context,
        [Option("channel", "The channel for updates")] DiscordChannel i_Channel)
        {
            ulong serverId = i_Context.Guild.Id;

            if (!Program.Servers.ContainsKey(serverId))
            {
                Program.Servers.Add(serverId, new ServerData { ServerId = serverId });
            }

            // Updated to match your new ServerData property
            Program.Servers[serverId].LeaderboardChannelId = i_Channel.Id;
            Program.SaveDatabase();

            await i_Context.CreateResponseAsync(InteractionResponseType.ChannelMessageWithSource,
            new DiscordInteractionResponseBuilder().WithContent($"📊 Leaderboard and update channel set to {i_Channel.Mention}."));
        }
    }
}