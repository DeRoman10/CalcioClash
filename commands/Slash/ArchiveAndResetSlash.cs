using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CalcioClash.database;
using CalcioClash.logic;
using DSharpPlus;
using DSharpPlus.Entities;
using DSharpPlus.Interactivity;
using DSharpPlus.SlashCommands;
using DSharpPlus.SlashCommands.Attributes;
using Microsoft.EntityFrameworkCore;

namespace CalcioClash.commands
{
    public class ArchiveAndResetSlash : ApplicationCommandModule
    {
        [SlashCommand("archive_and_reset", "Archives the current leaderboard to a new channel and resets scores.")]
        [SlashRequirePermissions(Permissions.ManageChannels | Permissions.Administrator)]
        public async Task ArchiveAndResetSlashAsync(InteractionContext ctx,
            [Option("channel_name", "The exact name for the new archive channel (e.g., season-1-archive)")] string i_ChannelName)
        {
            await ctx.CreateResponseAsync(InteractionResponseType.DeferredChannelMessageWithSource);
            ulong serverId = ctx.Guild.Id;

            // 1. Create the safe channel name and create the channel
            string safeChannelName = i_ChannelName.Replace(" ", "-").ToLower();
            var newChannel = await ctx.Guild.CreateTextChannelAsync(safeChannelName);
            await newChannel.SendMessageAsync($"🏆 **Archived Leaderboard** 🏆\n*Saved on {DateTime.UtcNow:dd/MM/yyyy}*");

            // 2. Fetch the broadcast pages using the logic layer
            List<Page> archivePages = await LeaderboardLogic.GenerateBroadcastPagesAsync(serverId);

            foreach (Page page in archivePages)
            {
                await newChannel.SendMessageAsync(new DiscordMessageBuilder().WithEmbed(page.Embed));
            }

            // 3. Open the DB and Reset Scores
            using (var db = new CalcioDbContext())
            {
                var profiles = await db.ServerProfiles
                                       .Include(p => p.Predictions)
                                       .Where(p => p.ServerId == serverId)
                                       .ToListAsync();

                foreach (var profile in profiles)
                {
                    profile.Score = 0;
                    profile.ExactScoresGuessed = 0;
                    db.Predictions.RemoveRange(profile.Predictions);
                }

                await db.SaveChangesAsync();
            }

            await ctx.EditResponseAsync(new DiscordWebhookBuilder()
                .WithContent($"✅ Leaderboard archived to {newChannel.Mention} and scores have been reset!"));
        }
    }
}