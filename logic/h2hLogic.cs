using System;
using System.Threading.Tasks;
using CalcioClash.database;
using DSharpPlus.Entities;
using Microsoft.EntityFrameworkCore;

namespace CalcioClash.logic
{
    public static class HeadToHeadLogic
    {
        public static async Task<(DiscordEmbedBuilder Embed, string ErrorMessage)> GenerateHeadToHeadEmbedAsync(ulong i_ServerId, DiscordUser i_Player1, DiscordUser i_Player2)
        {
            if (i_Player1.Id == i_Player2.Id)
            {
                return (null, "❌ You cannot compare yourself to yourself!");
            }

            using (var db = new CalcioDbContext())
            {
                // Fetch both profiles from the PostgreSQL database
                var player1Stats = await db.ServerProfiles
                    .FirstOrDefaultAsync(p => p.ServerId == i_ServerId && p.DiscordUserId == i_Player1.Id);

                var player2Stats = await db.ServerProfiles
                    .FirstOrDefaultAsync(p => p.ServerId == i_ServerId && p.DiscordUserId == i_Player2.Id);

                if (player1Stats == null || player2Stats == null || player1Stats.TotalPredictions == 0 || player2Stats.TotalPredictions == 0)
                {
                    return (null, "⚠️ Both users must have placed at least one prediction in this server to compare stats.");
                }

                string p1ScoreStr = player1Stats.Score > player2Stats.Score ? $"**{player1Stats.Score}** 🏆" : $"{player1Stats.Score}";
                string p2ScoreStr = player2Stats.Score > player1Stats.Score ? $"**{player2Stats.Score}** 🏆" : $"{player2Stats.Score}";

                string p1ExactStr = player1Stats.ExactScoresGuessed > player2Stats.ExactScoresGuessed ? $"**{player1Stats.ExactScoresGuessed}** 🎯" : $"{player1Stats.ExactScoresGuessed}";
                string p2ExactStr = player2Stats.ExactScoresGuessed > player1Stats.ExactScoresGuessed ? $"**{player2Stats.ExactScoresGuessed}** 🎯" : $"{player2Stats.ExactScoresGuessed}";

                string p1Name = player1Stats.Username ?? i_Player1.Username;
                string p2Name = player2Stats.Username ?? i_Player2.Username;

                var embed = new DiscordEmbedBuilder()
                    .WithTitle($"🥊 Head to Head: {p1Name} vs {p2Name}")
                    .WithColor(DiscordColor.Red)
                    .AddField("Stats", "Points\nExact Scores\nPredictions Made", true)
                    .AddField(p1Name, $"{p1ScoreStr}\n{p1ExactStr}\n{player1Stats.TotalPredictions}", true)
                    .AddField(p2Name, $"{p2ScoreStr}\n{p2ExactStr}\n{player2Stats.TotalPredictions}", true)
                    .WithTimestamp(DateTime.UtcNow);

                return (embed, null);
            }
        }
    }
}