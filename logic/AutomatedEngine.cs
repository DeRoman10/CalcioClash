using CalcioClash.commands;
using CalcioClash.config;
using CalcioClash.data;
using CalcioClash.database;
using DSharpPlus.Entities;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Timers;

namespace CalcioClash.logic
{
    public static class AutomatedEngine
    {
        private static Timer s_LiveSweepTimer;
        private static Timer s_DiscoveryTimer;
        private static bool s_IsLiveSweeping = false;
        private const int k_LiveSweepMs = 300000; // 5 mins
        private const int k_DiscoveryMs = 3600000; // 60 mins
        private const int k_ApiBatchLimit = 40;
        private const int k_RateLimitDelayMs = 250;
        private const int k_GracePeriodMins = 10;

        public static void StartEngine()
        {
            s_LiveSweepTimer = new Timer(k_LiveSweepMs);
            s_LiveSweepTimer.AutoReset = false;
            s_LiveSweepTimer.Elapsed += async (sender, e) => { await RunLiveCycleAsync(); };
            s_LiveSweepTimer.Start();

            s_DiscoveryTimer = new Timer(k_DiscoveryMs);
            s_DiscoveryTimer.AutoReset = false;
            s_DiscoveryTimer.Elapsed += async (sender, e) => { await RunDiscoveryCycleAsync(); };
            s_DiscoveryTimer.Start();

            Task.Run(async () =>
            {
                await Program.Matches.DiscoverAndFetchActiveFixturesAsync();
                await RunLiveCycleAsync();
            });

            Console.WriteLine("⚙️ Dual Automated Engine started! Live tracking and discovery running in background...");
        }

        private static async Task RunDiscoveryCycleAsync()
        {
            try
            {
                await Program.Matches.DiscoverAndFetchActiveFixturesAsync();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"⚠️ Discovery Sweep Failed: {ex.Message}");
            }
            finally
            {
                s_DiscoveryTimer.Start();
            }
        }

        private static async Task RunCatchUpSweepAsync()
        {
            List<int> missingMatchIds = new List<int>();
            DateTime rightNow = DateTime.UtcNow;

            foreach (KeyValuePair<int, Match> kvp in Program.Matches.UpcomingMatches)
            {
                Match match = kvp.Value;
                // Check if the match has started, and hasn't finished or been voided
                if (rightNow >= match.MatchDate &&
                    match.Status != MatchStatus.FullTime &&
                    match.Status != MatchStatus.AfterExtraTime &&
                    match.Status != MatchStatus.AfterPenalties &&
                    match.Status != MatchStatus.Postponed &&
                    match.Status != MatchStatus.Cancelled &&
                    match.Status != MatchStatus.Abandoned)
                {
                    missingMatchIds.Add(match.Id);
                }
            }

            if (missingMatchIds.Count == 0) return;

            Console.WriteLine($"🔍 [Live Tracking] Found {missingMatchIds.Count} active/missing matches. Fetching batched updates...");

            // Batch into groups of k_ApiBatchLimit (API-Sports limit for the ids endpoint)
            for (int i = 0; i < missingMatchIds.Count; i += k_ApiBatchLimit)
            {
                List<int> batch = missingMatchIds.GetRange(i, Math.Min(k_ApiBatchLimit, missingMatchIds.Count - i));
                string idString = string.Join("-", batch);

                // Make the API Call
                string rawJson = await Program.ApiClient.GetRawJsonAsync($"fixtures?ids={idString}", true);

                if (!string.IsNullOrEmpty(rawJson))
                {
                    ParseBatchedMatchData(rawJson);
                }

                // Respect the Rate Limit!
                await Task.Delay(k_RateLimitDelayMs);
            }
            await Program.Matches.SaveUpcomingMatchesToDatabaseAsync();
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

                    currentMatch.HomeScore = matchData["goals"]["home"].Type != Newtonsoft.Json.Linq.JTokenType.Null ? (int?)matchData["goals"]["home"] : null;
                    currentMatch.AwayScore = matchData["goals"]["away"].Type != Newtonsoft.Json.Linq.JTokenType.Null ? (int?)matchData["goals"]["away"] : null;

                    string apiStatus = matchData["fixture"]["status"]["short"].ToString();
                    bool isApiFinished = apiStatus == "FT" || apiStatus == "AET" || apiStatus == "PEN";

                    if (!isApiFinished)
                    {
                        currentMatch.Status = Program.Matches.ParseMatchStatus(apiStatus);
                        continue;
                    }

                    if (currentMatch.FinalWhistleDetectedAt == null)
                    {
                        currentMatch.FinalWhistleDetectedAt = DateTime.UtcNow;
                    }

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
                    int gracePeriodMinutes = k_GracePeriodMins;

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
                                string goalType = matchEvent["detail"].ToString();
                                if (matchEvent["type"].ToString() == "Goal" && (goalType == "Normal Goal" || goalType == "Penalty"))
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
                            currentMatch.HomeFouls = GetStatValue(homeStats, "Fouls");
                            currentMatch.AwayFouls = GetStatValue(awayStats, "Fouls");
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

        private static async Task RunLiveCycleAsync()
        {
            if (s_IsLiveSweeping)
            {
                Console.WriteLine("⚠️ [Engine] Live sweep is already in progress! Skipping duplicate call.");
                return;
            }

            s_IsLiveSweeping = true;

            try
            {
                await RunCatchUpSweepAsync();

                using (var db = new CalcioDbContext())
                {
                    var dbServers = await db.Servers.Include(s => s.TrackedTeams).ToListAsync();
                    bool databaseNeedsSaving = false;

                    foreach (var server in dbServers)
                    {
                        if (server.PredictionChannelId == 0 || !server.TrackedTeams.Any()) continue;

                        try
                        {
                            DiscordChannel targetChannel = await Program.Client.GetChannelAsync(server.PredictionChannelId);
                            bool serverLeaderboardNeedsUpdate = false;

                            var announcedResults = server.AnnouncedResultsCsv?.Split(',', StringSplitOptions.RemoveEmptyEntries).ToList() ?? new List<string>();

                            foreach (KeyValuePair<int, Match> matchKvp in Program.Matches.UpcomingMatches)
                            {
                                Match match = matchKvp.Value;
                                string matchIdStr = match.Id.ToString();

                                bool isTracked = server.TrackedTeams.Any(t => t.TeamId == match.HomeTeamId || t.TeamId == match.AwayTeamId);
                                bool isMatchFinished = match.Status == MatchStatus.FullTime ||
                                                       match.Status == MatchStatus.AfterExtraTime ||
                                                       match.Status == MatchStatus.AfterPenalties;

                                if (isMatchFinished && isTracked && !announcedResults.Contains(matchIdStr))
                                {
                                    if (match.FinalWhistleDetectedAt == null)
                                    {
                                        announcedResults.Add(matchIdStr);
                                        server.AnnouncedResultsCsv = string.Join(",", announcedResults);
                                        databaseNeedsSaving = true;
                                        continue;
                                    }

                                    var predictions = await db.Predictions
                                                              .Include(p => p.Profile)
                                                              .Where(p => p.Profile.ServerId == server.ServerId && p.MatchId == match.Id)
                                                              .ToListAsync();

                                    var rules = string.IsNullOrEmpty(server.PredictionRulesJson)
                                        ? PredictionRule.GetDefaultRules()
                                        : Newtonsoft.Json.JsonConvert.DeserializeObject<Dictionary<string, PredictionRule>>(server.PredictionRulesJson);

                                    foreach (var dbPrediction in predictions)
                                    {
                                        var logicPrediction = Prediction.FromDatabaseModel(dbPrediction);
                                        int earnedPoints = PointsCalc.CalculatePredictionScore(logicPrediction, match, rules);

                                        dbPrediction.Profile.Score += earnedPoints;

                                        if (dbPrediction.HomeScore == match.HomeScore && dbPrediction.AwayScore == match.AwayScore)
                                        {
                                            dbPrediction.Profile.ExactScoresGuessed++;
                                        }
                                    }

                                    string homeName = TeamAutocompleteProvider.GetTeamNameById(match.HomeTeamId);
                                    string awayName = TeamAutocompleteProvider.GetTeamNameById(match.AwayTeamId);
                                    string mvpName = match.MvpPlayerId.HasValue ? PlayerAutocompleteProvider.GetPlayerNameById(match.MvpPlayerId.Value) : "None";

                                    string scorersText = "";
                                    if (match.GoalscorerIds != null && match.GoalscorerIds.Count > 0)
                                    {
                                        List<string> scorerNames = new List<string>();
                                        foreach (int id in match.GoalscorerIds)
                                        {
                                            scorerNames.Add(PlayerAutocompleteProvider.GetPlayerNameById(id));
                                        }
                                        scorersText = $"🥅 **Scorers:** {string.Join(", ", scorerNames)}\n";
                                    }

                                    string resultText = $"🏁 **MATCH FINISHED!** 🏁\n\n" +
                                                        $"⚽ **{homeName} {match.HomeScore} - {match.AwayScore} {awayName}**\n\n" +
                                                        scorersText +
                                                        $"🌟 **MVP:** {mvpName}\n" +
                                                        $"Points have been calculated and updated!";

                                    await targetChannel.SendMessageAsync(resultText);

                                    announcedResults.Add(matchIdStr);
                                    server.AnnouncedResultsCsv = string.Join(",", announcedResults);
                                    databaseNeedsSaving = true;
                                    serverLeaderboardNeedsUpdate = true;
                                }
                            }


                            if (databaseNeedsSaving)
                            {
                                await db.SaveChangesAsync();
                                databaseNeedsSaving = false; 
                            }

                            if (serverLeaderboardNeedsUpdate && server.LeaderboardChannelId != 0)
                            {
                                try
                                {
                                    DiscordChannel lbChannel = await Program.Client.GetChannelAsync(server.LeaderboardChannelId);
                                    string lbText = await LeaderboardLogic.GenerateFullStandingsStringAsync(server.ServerId);
                                    await lbChannel.SendMessageAsync(lbText);
                                }
                                catch (Exception ex)
                                {
                                    Console.WriteLine($"Failed to send leaderboard update: {ex.Message}");
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine($"⚠️ Engine failed to post to server {server.ServerId}: {ex.Message}");
                        }
                    }

                    if (databaseNeedsSaving)
                    {
                        await db.SaveChangesAsync();
                    }
                }
            }
            finally
            {
                s_IsLiveSweeping = false;
                s_LiveSweepTimer.Start();
            }
        }
    }
}