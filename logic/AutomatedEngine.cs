using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Timers;
using CalcioClash.commands;
using CalcioClash.data;
using CalcioClash.config;
using DSharpPlus.Entities;

namespace CalcioClash.logic
{

    public static class AutomatedEngine
    {
        private static Timer s_EngineTimer;
        private const int k_EngineTimerMs = 300000;
        private const int k_ApiBatchLimit = 20;
        private const int k_RateLimitDelayMs = 2000;
        private const int k_GracePeriodMins = 10;
        private const int k_BufferMins = 100;



        public static void StartEngine()
        {
            s_EngineTimer = new Timer(k_EngineTimerMs);
            s_EngineTimer.AutoReset = false;
            s_EngineTimer.Elapsed += EngineTimer_Elapsed;
            s_EngineTimer.Start();
            Task.Run(async () =>
            {
                await RunCatchUpSweepAsync();
                await RunCycleAsync();
                s_EngineTimer.Start();
            });

            Console.WriteLine("⚙️ Automated Engine started! Scanning in background...");
        }

        private static async void EngineTimer_Elapsed(object sender, ElapsedEventArgs e)
        {
            await RunCycleAsync();
        }

        private static async Task RunCatchUpSweepAsync()
        {
            List<int> missingMatchIds = new List<int>();
            DateTime rightNow = DateTime.UtcNow;

            foreach (KeyValuePair<int, Match> kvp in Program.Matches.UpcomingMatches)
            {
                Match match = kvp.Value;



                // If the match time is in the past, and we haven't marked it as completely finished and we checks only when game most likely finished
                if (rightNow >= match.MatchDate.AddMinutes(k_BufferMins) &&
                    match.Status != MatchStatus.FullTime &&
                    match.Status != MatchStatus.AfterExtraTime &&
                    match.Status != MatchStatus.AfterPenalties)
                {
                    missingMatchIds.Add(match.Id);
                }
            }

            if (missingMatchIds.Count == 0) return;

            Console.WriteLine($"🔍 [Catch-Up] Found {missingMatchIds.Count} past matches. Fetching batched updates...");

            // Batch into groups of k_ApiBatchLimit (API-Sports limit for the ids endpoint)
            for (int i = 0; i < missingMatchIds.Count; i += k_ApiBatchLimit)
            {
                List<int> batch = missingMatchIds.GetRange(i, Math.Min(k_ApiBatchLimit, missingMatchIds.Count - i));
                string idString = string.Join("-", batch);

                // Make the API Call
                string rawJson = await Program.ApiClient.GetRawJsonAsync($"fixtures?ids={idString}");

                if (!string.IsNullOrEmpty(rawJson))
                {
                    ParseBatchedMatchData(rawJson);
                }

                // Respect the Rate Limit!
                await Task.Delay(k_RateLimitDelayMs);
            }
        }

        private static void ParseBatchedMatchData(string i_RawJson)
        {
            try
            {
                Newtonsoft.Json.Linq.JObject parsedJson = Newtonsoft.Json.Linq.JObject.Parse(i_RawJson);
                Newtonsoft.Json.Linq.JToken responseArray = parsedJson["response"];

                if (responseArray == null || !responseArray.HasValues) return;

                foreach (Newtonsoft.Json.Linq.JToken matchData in responseArray)
                {
                    int matchId = (int)matchData["fixture"]["id"];
                    if (!Program.Matches.UpcomingMatches.ContainsKey(matchId)) continue;

                    Match currentMatch = Program.Matches.UpcomingMatches[matchId];

                    // Update Live Scores
                    currentMatch.HomeScore = matchData["goals"]["home"].Type != Newtonsoft.Json.Linq.JTokenType.Null ? (int?)matchData["goals"]["home"] : null;
                    currentMatch.AwayScore = matchData["goals"]["away"].Type != Newtonsoft.Json.Linq.JTokenType.Null ? (int?)matchData["goals"]["away"] : null;

                    string apiStatus = matchData["fixture"]["status"]["short"].ToString();
                    bool isApiFinished = apiStatus == "FT" || apiStatus == "AET" || apiStatus == "PEN";

                    // If it's still live, just update the status and move on
                    if (!isApiFinished)
                    {
                        currentMatch.Status = Program.Matches.ParseMatchStatus(apiStatus);
                        continue;
                    }

                    // THE GRACE PERIOD LOGIC (Match has ended on the pitch)
                    if (currentMatch.FinalWhistleDetectedAt == null)
                    {
                        currentMatch.FinalWhistleDetectedAt = DateTime.UtcNow;
                    }

                    // Attempt to extract MVP
                    decimal highestRating = 0;
                    int? detectedMvpId = null;

                    if (matchData["players"] != null && matchData["players"].HasValues)
                    {
                        foreach (var teamRoster in matchData["players"])
                        {
                            foreach (var playerObj in teamRoster["players"])
                            {
                                var ratingToken = playerObj["statistics"][0]["games"]["rating"];
                                if (ratingToken.Type != Newtonsoft.Json.Linq.JTokenType.Null && decimal.TryParse(ratingToken.ToString(), out decimal currentRating))
                                {
                                    if (currentRating > highestRating)
                                    {
                                        highestRating = currentRating;
                                        detectedMvpId = (int)playerObj["player"]["id"];
                                    }
                                }
                            }
                        }
                    }

                    TimeSpan timeSinceWhistle = DateTime.UtcNow - currentMatch.FinalWhistleDetectedAt.Value;
                    int gracePeriodMinutes = k_GracePeriodMins; // The timeout buffer

                    if (detectedMvpId != null || timeSinceWhistle.TotalMinutes >= gracePeriodMinutes)
                    {
                        currentMatch.MvpPlayerId = detectedMvpId;
                        currentMatch.Status = Program.Matches.ParseMatchStatus(apiStatus);

                        if (matchData["events"] != null)
                        {
                            currentMatch.GoalscorerIds.Clear();
                            currentMatch.AssisterIds.Clear();
                            foreach (var matchEvent in matchData["events"])
                            {
                                if (matchEvent["type"].ToString() == "Goal" && matchEvent["detail"].ToString() == "Normal Goal")
                                {
                                    if (matchEvent["player"]["id"].Type != Newtonsoft.Json.Linq.JTokenType.Null)
                                        currentMatch.GoalscorerIds.Add((int)matchEvent["player"]["id"]);

                                    if (matchEvent["assist"]["id"].Type != Newtonsoft.Json.Linq.JTokenType.Null)
                                        currentMatch.AssisterIds.Add((int)matchEvent["assist"]["id"]);
                                }
                            }
                        }

                        if (matchData["statistics"] != null && matchData["statistics"].HasValues)
                        {
                            var homeStats = matchData["statistics"][0]["statistics"];
                            var awayStats = matchData["statistics"][1]["statistics"];

                            currentMatch.HomeCorners = GetStatValue(homeStats, "Corner Kicks");
                            currentMatch.AwayCorners = GetStatValue(awayStats, "Corner Kicks");

                            currentMatch.HomeYellowCards = GetStatValue(homeStats, "Yellow Cards");
                            currentMatch.AwayYellowCards = GetStatValue(awayStats, "Yellow Cards");

                            currentMatch.HomeRedCards = GetStatValue(homeStats, "Red Cards");
                            currentMatch.AwayRedCards = GetStatValue(awayStats, "Red Cards");

                            currentMatch.HomeTotalShots = GetStatValue(homeStats, "Total Shots");
                            currentMatch.AwayTotalShots = GetStatValue(awayStats, "Total Shots");
                        }

                        Console.WriteLine($"✅ [Engine] Match {currentMatch.Id} completely settled. Ready for grading.");
                    }
                    else
                    {
                        Console.WriteLine($"⏳ [Engine] Match {currentMatch.Id} finished, holding for MVP... ({Math.Round(timeSinceWhistle.TotalMinutes, 1)}/{gracePeriodMinutes} mins)");
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ [Catch-Up] JSON Parsing Error: {ex.Message}");
            }
        }
        private static int? GetStatValue(Newtonsoft.Json.Linq.JToken statsArray, string statName)
        {
            foreach (var stat in statsArray)
            {
                if (stat["type"].ToString() == statName && stat["value"].Type != Newtonsoft.Json.Linq.JTokenType.Null)
                {
                    if (int.TryParse(stat["value"].ToString(), out int val)) return val;
                }
            }
            return null;
        }



        private static async Task RunCycleAsync()
        {
            bool databaseNeedsSaving = false;

            try
            {
                await RunCatchUpSweepAsync();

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
                                databaseNeedsSaving = true;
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
                            databaseNeedsSaving = true;
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"⚠️ Engine failed to post to server {serverData.ServerId}: {ex.Message}");
                    }
                }

                if (databaseNeedsSaving)
                {
                    await Program.SaveDatabase();
                }
            }
            finally
            {
                s_EngineTimer.Start();
            }
        }
    }
}