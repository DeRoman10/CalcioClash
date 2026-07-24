using System;
using System.Threading.Tasks;
using CalcioClash.database;
using DSharpPlus.Entities;
using Microsoft.EntityFrameworkCore;

namespace CalcioClash.logic
{
    public static class Profile
    {
        // Notice this is now an async Task
        public static async Task<(DiscordEmbedBuilder Embed, string ErrorMessage)> GenerateProfileEmbedAsync(ulong i_ServerId, DiscordUser i_TargetUser)
        {
            using (var db = new CalcioDbContext())
            {
                var profile = await db.ServerProfiles
                                      .FirstOrDefaultAsync(p => p.ServerId == i_ServerId && p.DiscordUserId == i_TargetUser.Id);

                if (profile == null || profile.TotalPredictions == 0)
                {
                    return (null, $"📊 {i_TargetUser.Username} hasn't placed any predictions yet!");
                }

                double accuracy = profile.TotalPredictions > 0
                    ? ((double)profile.ExactScoresGuessed / profile.TotalPredictions) * 100
                    : 0;

                var embed = new DiscordEmbedBuilder()
                    .WithTitle($"👤 Profile: {profile.Username}")
                    .WithThumbnail(i_TargetUser.AvatarUrl)
                    .WithColor(DiscordColor.Azure)
                    .AddField("🏆 Total Points", $"{profile.Score}", true)
                    .AddField("📝 Predictions Made", $"{profile.TotalPredictions}", true)
                    .AddField("🎯 Exact Scores Hit", $"{profile.ExactScoresGuessed}", true)
                    .AddField("📈 Exact Score Accuracy", $"{accuracy:F1}%", true)
                    .WithTimestamp(DateTime.UtcNow);

                return (embed, null);
            }
        }
    }
}