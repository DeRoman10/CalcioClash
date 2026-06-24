using System;
using CalcioClash.data;
using DSharpPlus.Entities;

namespace CalcioClash.logic
{
    public static class Profile
    {
        public static (DiscordEmbedBuilder Embed, string ErrorMessage) GenerateProfileEmbed(ulong i_ServerId, DiscordUser i_TargetUser)
        {
            if (!Program.Servers.ContainsKey(i_ServerId))
            {
                return (null, "⚠️ No data found for this server.");
            }

            ServerData serverData = Program.Servers[i_ServerId];

            if (!serverData.ServerUsers.TryGetValue(i_TargetUser.Id, out User userStats) || userStats.TotalPredictions == 0)
            {
                return (null, "📊 You haven't placed any predictions yet!");
            }

            double accuracy = userStats.TotalPredictions > 0
                ? ((double)userStats.ExactScoresGuessed / userStats.TotalPredictions) * 100
                : 0;

            var embed = new DiscordEmbedBuilder()
                .WithTitle($"👤 Profile: {userStats.Username}")
                .WithThumbnail(i_TargetUser.AvatarUrl)
                .WithColor(DiscordColor.Azure)
                .AddField("🏆 Total Points", $"{userStats.Score}", true)
                .AddField("📝 Predictions Made", $"{userStats.TotalPredictions}", true)
                .AddField("🎯 Exact Scores Hit", $"{userStats.ExactScoresGuessed}", true)
                .AddField("📈 Exact Score Accuracy", $"{accuracy:F1}%", true)
                .WithTimestamp(DateTime.UtcNow);

            return (embed, null);
        }
    }
}