using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CalcioClash.data;
using CalcioClash.logic;
using DSharpPlus;
using DSharpPlus.Entities;
using DSharpPlus.Interactivity;
using DSharpPlus.SlashCommands;
using DSharpPlus.SlashCommands.Attributes;

namespace CalcioClash.commands
{
    public class ArchiveAndResetSlash : ApplicationCommandModule
    {
        [SlashCommand("archive_and_reset", "Archives the current leaderboard to a new channel and resets scores.")]
        [SlashRequirePermissions(Permissions.ManageChannels | Permissions.Administrator)]
        public async Task ArchiveAndResetSlashAsync(InteractionContext ctx,
            [Option("channel_name", "The exact name for the new archive channel (e.g., season-1-archive)")] string i_ChannelName)
        {
            ServerData serverData = Program.Servers[ctx.Guild.Id];

            string safeChannelName = i_ChannelName.Replace(" ", "-").ToLower();

            var newChannel = await ctx.Guild.CreateTextChannelAsync(safeChannelName);

            await newChannel.SendMessageAsync($"🏆 **Archived Leaderboard** 🏆\n*Saved on {DateTime.UtcNow:dd/MM/yyyy}*");

            List<Page> archivePages = LeaderboardLogic.GenerateBroadcastPages(serverData);

            foreach (Page page in archivePages)
            {
                await newChannel.SendMessageAsync(new DiscordMessageBuilder().WithEmbed(page.Embed));
            }

            // 6. Reset scores
            foreach (var user in serverData.ServerUsers.Values)
            {
                user.Score = 0;
                user.ExactScoresGuessed = 0;
                user.MatchPredictions.Clear();
            }
            Program.SaveDatabase();

            await ctx.CreateResponseAsync(InteractionResponseType.ChannelMessageWithSource,
                new DiscordInteractionResponseBuilder().WithContent($"✅ Leaderboard archived to {newChannel.Mention} and scores have been reset!").AsEphemeral(true));
        }
    }
}