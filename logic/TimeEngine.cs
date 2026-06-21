using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Timers;
using CalcioClash.data;
using DSharpPlus.Entities;

namespace CalcioClash.logic
{
    public static class TimekeeperEngine
    {
        private static Timer s_TimekeeperTimer;

        public static void StartEngine()
        {
            // Runs every 1 minute (60,000 milliseconds)
            s_TimekeeperTimer = new Timer(60000);
            s_TimekeeperTimer.AutoReset = false;
            s_TimekeeperTimer.Elapsed += async (sender, e) => await RunTimekeeperCycleAsync();
            s_TimekeeperTimer.Start();

            Console.WriteLine("⏱️ Timekeeper Engine started! Watching the clock...");
        }

        private static async Task RunTimekeeperCycleAsync()
        {
            bool databaseNeedsSaving = false;
            try
            {
                foreach (KeyValuePair<ulong, ServerData> serverKvp in Program.Servers)
                {
                    ServerData serverData = serverKvp.Value;
                    if (serverData.PredictionChannelId == 0 || serverData.FavoriteTeams.Count == 0) continue;

                    DiscordChannel targetChannel = null;
                    try
                    {
                        targetChannel = await Program.Client.GetChannelAsync(serverData.PredictionChannelId);
                    }
                    catch { continue; } // If the channel was deleted, skip this server

                    foreach (KeyValuePair<int, Match> matchKvp in Program.Matches.UpcomingMatches)
                    {
                        Match match = matchKvp.Value;
                        if (match.Status == MatchStatus.FullTime || match.Status == MatchStatus.AfterExtraTime ||
                            match.Status == MatchStatus.AfterPenalties || match.Status == MatchStatus.Postponed ||
                            match.Status == MatchStatus.Cancelled || match.Status == MatchStatus.Abandoned)
                        {
                            continue;
                        }

                        TimeSpan timeUntilMatch = match.MatchDate - DateTime.UtcNow;

                        bool isTracked = serverData.FavoriteTeams.Contains(match.HomeTeamId) ||
                                         serverData.FavoriteTeams.Contains(match.AwayTeamId);

                        if (!isTracked) continue;

                        string homeName = commands.TeamAutocompleteProvider.GetTeamNameById(match.HomeTeamId);
                        string awayName = commands.TeamAutocompleteProvider.GetTeamNameById(match.AwayTeamId);

                        if (timeUntilMatch.TotalDays <= 7 && timeUntilMatch.TotalHours > 2)
                        {
                            if (!serverData.AnnouncedMatches.Contains(match.Id))
                            {
                                string announcementText = $"🚨 **NEW MATCH OPEN FOR PREDICTIONS!** 🚨\n\n" +
                                                          $"⚽ **{homeName} vs {awayName}**\n" +
                                                          $"📅 {match.MatchDate:dddd, MMMM dd} at {match.MatchDate:HH:mm} UTC\n\n" +
                                                          $"Type `/predict` to submit your slip! Predictions lock exactly 2 hours before kickoff.";
                                await targetChannel.SendMessageAsync(announcementText);

                                serverData.AnnouncedMatches.Add(match.Id);
                                databaseNeedsSaving = true;
                            }
                        }

                        if (timeUntilMatch.TotalHours <= 1)
                        {
                            if (!serverData.ClosedMatches.Contains(match.Id))
                            {
                                if (timeUntilMatch.TotalHours >= 0)
                                {
                                    string closeText = $"🔒 **BETS ARE OFF!** 🔒\n\n" +
                                                       $"Warmups are underway for **{homeName} vs {awayName}**.\n" +
                                                       $"No more predictions allowed for this fixture.";

                                    await targetChannel.SendMessageAsync(closeText);
                                }

                                serverData.ClosedMatches.Add(match.Id);
                                databaseNeedsSaving = true;
                            }
                        }
                    }
                }

                if (databaseNeedsSaving)
                {
                    await Program.SaveDatabase();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"⚠️ Timekeeper failed: {ex.Message}");
            }
            finally
            {
                s_TimekeeperTimer.Start();
            }
        }
    }
}