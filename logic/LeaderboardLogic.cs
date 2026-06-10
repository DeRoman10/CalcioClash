using System;
using System.Collections.Generic;
using DSharpPlus.Entities;
using DSharpPlus.Interactivity;
using CalcioClash.data;

namespace CalcioClash.logic
{
    public static class LeaderboardLogic
    {
        private static int ComparePlayerPointsDescending(User i_PlayerOne, User i_PlayerTwo)
        {
            return i_PlayerTwo.Score.CompareTo(i_PlayerOne.Score);
        }

        private static int CalculateTotalPages(int i_TotalPlayers, int i_PlayersPerPage)
        {
            double exactPageCount = (double)i_TotalPlayers / i_PlayersPerPage;
            int totalPages = (int)Math.Ceiling(exactPageCount);
            if (totalPages == 0)
            {
                return 1;
            }
            return totalPages;
        }

        private static List<User> ExtractPlayersForPage(List<User> i_LeaderboardData, int i_PageIndex, int i_PlayersPerPage)
        {
            List<User> playersChunk = new List<User>();
            int startIndex = i_PageIndex * i_PlayersPerPage;
            int endIndex = startIndex + i_PlayersPerPage;

            for (int loopIndex = startIndex; loopIndex < endIndex; loopIndex++)
            {
                if (loopIndex >= i_LeaderboardData.Count)
                {
                    break;
                }
                playersChunk.Add(i_LeaderboardData[loopIndex]);
            }

            return playersChunk;
        }

        private static string BuildScoreboardTable(List<User> i_PlayersChunk, int i_StartingPosition)
        {
            int maxNameLength = 6;
            foreach (User player in i_PlayersChunk)
            {
                if (player.Username.Length > maxNameLength)
                {
                    maxNameLength = player.Username.Length;
                }
            }

            if (maxNameLength > 18)
            {
                maxNameLength = 18;
            }

            List<string> tableLines = new List<string>();

            tableLines.Add("```text");

            string headerNameColumn = "Player".PadRight(maxNameLength);
            tableLines.Add($" Pos | {headerNameColumn} | Pts");

            int totalLineLength = 14 + maxNameLength;
            tableLines.Add(new string('-', totalLineLength));

            int currentPosition = i_StartingPosition;
            foreach (User currentPlayer in i_PlayersChunk)
            {
                string displayName = currentPlayer.Username;

                if (displayName.Length > maxNameLength)
                {
                    displayName = displayName.Substring(0, maxNameLength);
                }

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

        private static string BuildUserLeaderboard(List<User> i_LeaderboardData, ulong i_RequestingUserId)
        {
            int userIndex = -1;
            for (int searchIndex = 0; searchIndex < i_LeaderboardData.Count; searchIndex++)
            {
                if (i_LeaderboardData[searchIndex].Id == i_RequestingUserId)
                {
                    userIndex = searchIndex;
                    break;
                }
            }
            if (userIndex != -1)
            {
                int userServerRank = userIndex + 1;
                User userStats = i_LeaderboardData[userIndex];
                return $"**Your Position:** #{userServerRank} | **Points:** {userStats.Score} pts";
            }
            return "You are not ranked yet.";
        }

        public static List<Page> GeneratePages(ServerData i_ServerData, DiscordUser i_RequestingUser)
        {
            List<User> leaderboardData = new List<User>();
            foreach (KeyValuePair<ulong, User> userKvp in i_ServerData.ServerUsers)
            {
                if (userKvp.Value.Score > 0)
                {
                    leaderboardData.Add(userKvp.Value);
                }
            }
            leaderboardData.Sort(ComparePlayerPointsDescending);

            string userRankString = BuildUserLeaderboard(leaderboardData, i_RequestingUser.Id);

            const int k_PlayersPerPage = 20;
            int totalPages = CalculateTotalPages(leaderboardData.Count, k_PlayersPerPage);

            var leaderboardPages = new List<Page>();

            if (leaderboardData.Count == 0)
            {
                Page emptyPage = CreateLeaderboardPage(userRankString, "No players have scored points yet!", 0, 1, i_RequestingUser);
                leaderboardPages.Add(emptyPage);
                return leaderboardPages;
            }

            for (int pageIndex = 0; pageIndex < totalPages; pageIndex++)
            {
                List<User> playersChunk = ExtractPlayersForPage(leaderboardData, pageIndex, k_PlayersPerPage);
                int startingPosition = (pageIndex * k_PlayersPerPage) + 1;
                string scoreboardTable = BuildScoreboardTable(playersChunk, startingPosition);

                Page newPage = CreateLeaderboardPage(userRankString, scoreboardTable, pageIndex, totalPages, i_RequestingUser);
                leaderboardPages.Add(newPage);
            }

            return leaderboardPages;
        }
        public static List<Page> GenerateBroadcastPages(ServerData i_ServerData)
        {
            List<User> leaderboardData = new List<User>();
            foreach (KeyValuePair<ulong, User> userKvp in i_ServerData.ServerUsers)
            {
                if (userKvp.Value.Score > 0)
                {
                    leaderboardData.Add(userKvp.Value);
                }
            }
            leaderboardData.Sort(ComparePlayerPointsDescending);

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
                List<User> playersChunk = ExtractPlayersForPage(leaderboardData, pageIndex, k_PlayersPerPage);
                int startingPosition = (pageIndex * k_PlayersPerPage) + 1;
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

        public static string GenerateFullStandingsString(ServerData i_ServerData)
        {
            List<User> leaderboardData = new List<User>();
            foreach (KeyValuePair<ulong, User> userKvp in i_ServerData.ServerUsers)
            {
                if (userKvp.Value.Score > 0)
                {
                    leaderboardData.Add(userKvp.Value);
                }
            }

            leaderboardData.Sort(ComparePlayerPointsDescending);

            if (leaderboardData.Count == 0)
            {
                return "🏆 **FINAL STANDINGS** 🏆\nNo players scored any points!";
            }

            string scoreboardTable = BuildScoreboardTable(leaderboardData, 1);

            return $"🏆 **FINAL STANDINGS** 🏆\n{scoreboardTable}";
        }
    }
}