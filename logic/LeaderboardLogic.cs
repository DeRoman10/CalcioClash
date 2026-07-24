using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CalcioClash.database;
using DSharpPlus.Entities;
using DSharpPlus.Interactivity;
using Microsoft.EntityFrameworkCore;

namespace CalcioClash.logic
{
    public static class LeaderboardLogic
    {
        private static int CalculateTotalPages(int i_TotalPlayers, int i_PlayersPerPage)
        {
            double exactPageCount = (double)i_TotalPlayers / i_PlayersPerPage;
            int totalPages = (int)Math.Ceiling(exactPageCount);
            return totalPages == 0 ? 1 : totalPages;
        }

        private static string BuildScoreboardTable(List<DbServerProfile> i_PlayersChunk, int i_StartingPosition)
        {
            int maxNameLength = 6;
            foreach (DbServerProfile player in i_PlayersChunk)
            {
                if (player.Username != null && player.Username.Length > maxNameLength)
                {
                    maxNameLength = player.Username.Length;
                }
            }
            if (maxNameLength > 18) maxNameLength = 18;

            List<string> tableLines = new List<string>();
            tableLines.Add("```text");
            string headerNameColumn = "Player".PadRight(maxNameLength);
            tableLines.Add($" Pos | {headerNameColumn} | Pts");

            int totalLineLength = 14 + maxNameLength;
            tableLines.Add(new string('-', totalLineLength));

            int currentPosition = i_StartingPosition;
            foreach (DbServerProfile currentPlayer in i_PlayersChunk)
            {
                string displayName = currentPlayer.Username ?? "Unknown";
                if (displayName.Length > maxNameLength) displayName = displayName.Substring(0, maxNameLength);

                string paddedPosition = currentPosition.ToString().PadLeft(3);
                string paddedName = displayName.PadRight(maxNameLength);

                tableLines.Add($"{paddedPosition} | {paddedName} | {currentPlayer.Score}");
                currentPosition++;
            }
            tableLines.Add("```");
            return string.Join("\n", tableLines);
        }

        private static Page CreateLeaderboardPage(string i_UserRankString, string i_ScoreboardTable, int i_PageIndex, int i_TotalPages, DiscordUser i_RequestingUser)
        {
            string embedDescription = $"{i_UserRankString}\n\n{i_ScoreboardTable}";

            var embedMessage = new DiscordEmbedBuilder()
                .WithTitle("LEADERBOARD")
                .WithDescription(embedDescription)
                .WithColor(DiscordColor.Gold)
                .WithFooter($"Page {i_PageIndex + 1}/{i_TotalPages} • Requested by {i_RequestingUser.Username}", i_RequestingUser.AvatarUrl)
                .WithTimestamp(DateTime.UtcNow);

            return new Page(null, embedMessage);
        }

        public static async Task<List<Page>> GeneratePagesAsync(ulong i_ServerId, DiscordUser i_RequestingUser)
        {
            using (var db = new CalcioDbContext())
            {
                // Fetch and sort directly via PostgreSQL
                var leaderboardData = await db.ServerProfiles
                    .Where(p => p.ServerId == i_ServerId && p.Score > 0)
                    .OrderByDescending(p => p.Score)
                    .ToListAsync();

                // Calculate User's Rank
                string userRankString = "You are not ranked yet.";
                int userIndex = leaderboardData.FindIndex(p => p.DiscordUserId == i_RequestingUser.Id);
                if (userIndex != -1)
                {
                    userRankString = $"**Your Position:** #{userIndex + 1} | **Points:** {leaderboardData[userIndex].Score} pts";
                }

                const int k_PlayersPerPage = 20;
                int totalPages = CalculateTotalPages(leaderboardData.Count, k_PlayersPerPage);
                var leaderboardPages = new List<Page>();

                if (leaderboardData.Count == 0)
                {
                    Page emptyPage = CreateLeaderboardPage(userRankString, "No players have scored points yet!", 0, 1, i_RequestingUser);
                    leaderboardPages.Add(emptyPage);
                    return leaderboardPages;
                }

                // Chunk lists into multiple pages
                for (int pageIndex = 0; pageIndex < totalPages; pageIndex++)
                {
                    int startIndex = pageIndex * k_PlayersPerPage;
                    int count = Math.Min(k_PlayersPerPage, leaderboardData.Count - startIndex);
                    List<DbServerProfile> playersChunk = leaderboardData.GetRange(startIndex, count);

                    int startingPosition = startIndex + 1;
                    string scoreboardTable = BuildScoreboardTable(playersChunk, startingPosition);

                    Page newPage = CreateLeaderboardPage(userRankString, scoreboardTable, pageIndex, totalPages, i_RequestingUser);
                    leaderboardPages.Add(newPage);
                }

                return leaderboardPages;
            }
        }

        public static async Task<List<Page>> GenerateBroadcastPagesAsync(ulong i_ServerId)
        {
            using (var db = new CalcioDbContext())
            {
                var leaderboardData = await db.ServerProfiles
                    .Where(p => p.ServerId == i_ServerId && p.Score > 0)
                    .OrderByDescending(p => p.Score)
                    .ToListAsync();

                const int k_PlayersPerPage = 20;
                int totalPages = CalculateTotalPages(leaderboardData.Count, k_PlayersPerPage);

                var leaderboardPages = new List<Page>();
                string headerText = "🏆 **MATCH FINISHED - UPDATED STANDINGS** 🏆";

                if (leaderboardData.Count == 0)
                {
                    var emptyEmbed = new DiscordEmbedBuilder()
                        .WithTitle("LEADERBOARD")
                        .WithDescription($"{headerText}\n\nNo players have scored points yet!")
                        .WithColor(DiscordColor.Gold)
                        .WithTimestamp(DateTime.UtcNow);
                    leaderboardPages.Add(new Page(null, emptyEmbed));
                    return leaderboardPages;
                }

                for (int pageIndex = 0; pageIndex < totalPages; pageIndex++)
                {
                    int startIndex = pageIndex * k_PlayersPerPage;
                    int count = Math.Min(k_PlayersPerPage, leaderboardData.Count - startIndex);
                    List<DbServerProfile> playersChunk = leaderboardData.GetRange(startIndex, count);

                    int startingPosition = startIndex + 1;
                    string scoreboardTable = BuildScoreboardTable(playersChunk, startingPosition);

                    var embedMessage = new DiscordEmbedBuilder()
                        .WithTitle("LEADERBOARD")
                        .WithDescription($"{headerText}\n\n{scoreboardTable}")
                        .WithColor(DiscordColor.Gold)
                        .WithFooter($"Page {pageIndex + 1}/{totalPages} • Automated Broadcast")
                        .WithTimestamp(DateTime.UtcNow);

                    leaderboardPages.Add(new Page(null, embedMessage));
                }

                return leaderboardPages;
            }
        }

        public static async Task<string> GenerateFullStandingsStringAsync(ulong i_ServerId)
        {
            using (var db = new CalcioDbContext())
            {
                var leaderboardData = await db.ServerProfiles
                    .Where(p => p.ServerId == i_ServerId && p.Score > 0)
                    .OrderByDescending(p => p.Score)
                    .ToListAsync();

                if (leaderboardData.Count == 0)
                {
                    return "🏆 **FINAL STANDINGS** 🏆\nNo players scored any points!";
                }

                string scoreboardTable = BuildScoreboardTable(leaderboardData, 1);
                return $"🏆 **FINAL STANDINGS** 🏆\n{scoreboardTable}";
            }
        }
    }
}