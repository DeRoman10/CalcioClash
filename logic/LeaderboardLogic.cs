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

        // for testing
        private static List<User> GetMockLeaderboardData(IEnumerable<DiscordMember> i_ServerMembers)
        {
            var randomGenerator = new Random();
            List<User> leaderboardData = new List<User>();

            foreach (DiscordMember guildMember in i_ServerMembers)
            {
                User newPlayer = new User();
                newPlayer.Score = randomGenerator.Next(0, 50);
                if (newPlayer.Score > 0)
                {
                    newPlayer.Id = guildMember.Id;
                    newPlayer.Username = guildMember.DisplayName;

                    leaderboardData.Add(newPlayer);
                }
            }

            return leaderboardData;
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

        public static List<Page> GeneratePages(IEnumerable<DiscordMember> i_ServerMembers, DiscordUser i_RequestingUser)
        {
            List<User> leaderboardData = GetMockLeaderboardData(i_ServerMembers);
            leaderboardData.Sort(ComparePlayerPointsDescending);

            string userRankString = BuildUserLeaderboard(leaderboardData, i_RequestingUser.Id);

            const int k_PlayersPerPage = 20;
            int totalPages = CalculateTotalPages(leaderboardData.Count, k_PlayersPerPage);

            var leaderboardPages = new List<Page>();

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
    }
}