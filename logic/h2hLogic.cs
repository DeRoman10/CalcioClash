using System;
using CalcioClash.data;
using DSharpPlus.Entities;

namespace CalcioClash.logic
{
    public static class HeadToHeadLogic
    {
        public static (DiscordEmbedBuilder Embed, string ErrorMessage) GenerateHeadToHeadEmbed(ulong i_ServerId, DiscordUser i_Player1, DiscordUser i_Player2)
        {
            if (!Program.Servers.ContainsKey(i_ServerId))
            {
                return (null, "⚠️ No data found for this server.");
            }

            if (i_Player1.Id == i_Player2.Id)
            {
                return (null, "❌ You cannot compare yourself to yourself!");
            }

            ServerData serverData = Program.Servers[i_ServerId];

            bool hasPlayer1 = serverData.ServerUsers.TryGetValue(i_Player1.Id, out User player1Stats);
            bool hasPlayer2 = serverData.ServerUsers.TryGetValue(i_Player2.Id, out User player2Stats);

            if (!hasPlayer1 || !hasPlayer2)
            {
                return (null, "⚠️ Both users must have placed at least one prediction to compare stats.");
            }

            // Bold the winner of each stat and add a trophy/target emoji
            string p1ScoreStr = player1Stats.Score > player2Stats.Score ? $"**{player1Stats.Score}** 🏆" : $"{player1Stats.Score}";
            string p2ScoreStr = player2Stats.Score > player1Stats.Score ? $"**{player2Stats.Score}** 🏆" : $"{player2Stats.Score}";

            string p1ExactStr = player1Stats.ExactScoresGuessed > player2Stats.ExactScoresGuessed ? $"**{player1Stats.ExactScoresGuessed}** 🎯" : $"{player1Stats.ExactScoresGuessed}";
            string p2ExactStr = player2Stats.ExactScoresGuessed > player1Stats.ExactScoresGuessed ? $"**{player2Stats.ExactScoresGuessed}** 🎯" : $"{player2Stats.ExactScoresGuessed}";

            var embed = new DiscordEmbedBuilder()
                .WithTitle($"🥊 Head to Head: {player1Stats.Username} vs {player2Stats.Username}")
                .WithColor(DiscordColor.Red)
                .AddField("Stats", "Points\nExact Scores\nPredictions Made", true)
                .AddField(player1Stats.Username, $"{p1ScoreStr}\n{p1ExactStr}\n{player1Stats.TotalPredictions}", true)
                .AddField(player2Stats.Username, $"{p2ScoreStr}\n{p2ExactStr}\n{player2Stats.TotalPredictions}", true)
                .WithTimestamp(DateTime.UtcNow);

            return (embed, null);
        }
    }
}