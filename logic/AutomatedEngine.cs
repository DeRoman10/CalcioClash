using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Timers;
using CalcioClash.commands;
using CalcioClash.data;
using DSharpPlus.Entities;

namespace CalcioClash.logic
{
    public static class AutomatedEngine
    {
        private static Timer s_EngineTimer;

        public static void StartEngine()
        {
            s_EngineTimer = new Timer(300000);
            s_EngineTimer.AutoReset = false;
            s_EngineTimer.Elapsed += EngineTimer_Elapsed;
            s_EngineTimer.Start();
            _ = RunCycleAsync();

            Console.WriteLine("⚙️ Automated Engine started! Scanning in background...");
        }

        private static async void EngineTimer_Elapsed(object sender, ElapsedEventArgs e)
        {
            await RunCycleAsync();
        }

        private static async Task RunCycleAsync()
        {
            try
            {
                foreach (KeyValuePair<ulong, ServerData> serverKvp in Program.Servers)
                {
                    ServerData serverData = serverKvp.Value;

                    if (serverData.PredictionChannelId == 0 || serverData.FavoriteTeams.Count == 0)
                    {
                        continue;
                    }

                    try
                    {
                        DiscordChannel targetChannel = await Program.Client.GetChannelAsync(serverData.PredictionChannelId);

                        foreach (KeyValuePair<int, Match> matchKvp in Program.Matches.UpcomingMatches)
                        {
                            Match match = matchKvp.Value;
                            TimeSpan timeUntilMatch = match.MatchDate - DateTime.UtcNow;

                            string homeName = TeamAutocompleteProvider.GetTeamNameById(match.HomeTeamId);
                            string awayName = TeamAutocompleteProvider.GetTeamNameById(match.AwayTeamId);

                            bool isTracked = serverData.FavoriteTeams.Contains(match.HomeTeamId) ||
                                             serverData.FavoriteTeams.Contains(match.AwayTeamId);

                            bool isMatchFinished = match.Status == MatchStatus.FullTime ||
                                                   match.Status == MatchStatus.AfterExtraTime ||
                                                   match.Status == MatchStatus.AfterPenalties;

                            if (isMatchFinished && isTracked && !serverData.AnnouncedResults.Contains(match.Id))
                            {
                                foreach (KeyValuePair<ulong, User> userKvp in serverData.ServerUsers)
                                {
                                    User user = userKvp.Value;
                                    if (user.MatchPredictions.TryGetValue(match.Id, out Prediction userSlip))
                                    {
                                        int earnedPoints = PointsCalc.CalculatePredictionScore(userSlip, match, serverData);
                                        user.Score += earnedPoints;
                                    }
                                }

                                string mvpName = match.MvpPlayerId.HasValue ? PlayerAutocompleteProvider.GetPlayerNameById(match.MvpPlayerId.Value) : "None";

                                List<string> scorerNames = new List<string>();
                                foreach (int id in match.GoalscorerIds)
                                {
                                    scorerNames.Add(PlayerAutocompleteProvider.GetPlayerNameById(id));
                                }
                                string scorersStr = scorerNames.Count > 0 ? string.Join(", ", scorerNames) : "None";

                                string resultText = $"🏁 **MATCH FINISHED!** 🏁\n\n" +
                                                    $"⚽ **{homeName} {match.HomeScore} - {match.AwayScore} {awayName}**\n\n" +
                                                    $"🌟 **MVP:** {mvpName}\n" +
                                                    $"🎯 **Goalscorers:** {scorersStr}\n\n" +
                                                    $"Points have been calculated and updated!";

                                await targetChannel.SendMessageAsync(resultText);

                                if (serverData.LeaderboardChannelId != 0)
                                {
                                    try
                                    {
                                        DiscordChannel lbChannel = await Program.Client.GetChannelAsync(serverData.LeaderboardChannelId);

                                        string lbText = LeaderboardLogic.GenerateFullStandingsString(serverData);

                                        await lbChannel.SendMessageAsync(lbText);
                                    }
                                    catch (Exception ex)
                                    {
                                        Console.WriteLine($"Failed to send leaderboard update: {ex.Message}");
                                    }
                                }

                                serverData.AnnouncedResults.Add(match.Id);
                                Program.SaveDatabase();
                            }

                            if (timeUntilMatch.TotalDays > 7 || timeUntilMatch.TotalSeconds < 0) continue;
                            if (!isTracked) continue;
                            if (serverData.AnnouncedMatches.Contains(match.Id)) continue;

                            string announcementText = $"🚨 **NEW MATCH OPEN FOR PREDICTIONS!** 🚨\n\n" +
                                                      $"⚽ **{homeName} vs {awayName}**\n" +
                                                      $"📅 {match.MatchDate:dddd, MMMM dd} at {match.MatchDate:HH:mm} UTC\n\n" +
                                                      $"Type `/predict` to submit your slip before kickoff!";
                            await targetChannel.SendMessageAsync(announcementText);

                            serverData.AnnouncedMatches.Add(match.Id);
                            Program.SaveDatabase();
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"⚠️ Engine failed to post to server {serverData.ServerId}: {ex.Message}");
                    }
                }
            }
            finally
            {
                s_EngineTimer.Start();
            }
        }
    }
}