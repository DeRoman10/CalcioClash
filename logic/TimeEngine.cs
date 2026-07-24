using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Timers;
using CalcioClash.data;
using CalcioClash.database;
using DSharpPlus.Entities;
using Microsoft.EntityFrameworkCore;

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
                using (var db = new CalcioDbContext())
                {
                    // Fetch all servers and their tracked teams from the database
                    var dbServers = await db.Servers.Include(s => s.TrackedTeams).ToListAsync();

                    foreach (var server in dbServers)
                    {
                        if (server.PredictionChannelId == 0 || !server.TrackedTeams.Any()) continue;

                        DiscordChannel targetChannel = null;
                        try
                        {
                            targetChannel = await Program.Client.GetChannelAsync(server.PredictionChannelId);
                        }
                        catch
                        {
                            continue; // If the channel was deleted, skip this server
                        }

                        // Parse the CSV strings from the database into workable lists
                        var announcedMatches = server.AnnouncedMatchesCsv?.Split(',', StringSplitOptions.RemoveEmptyEntries).ToList() ?? new List<string>();
                        var closedMatches = server.ClosedMatchesCsv?.Split(',', StringSplitOptions.RemoveEmptyEntries).ToList() ?? new List<string>();

                        foreach (KeyValuePair<int, Match> matchKvp in Program.Matches.UpcomingMatches)
                        {
                            Match match = matchKvp.Value;
                            string matchIdStr = match.Id.ToString();

                            if (match.Status == MatchStatus.FullTime || match.Status == MatchStatus.AfterExtraTime ||
                                match.Status == MatchStatus.AfterPenalties || match.Status == MatchStatus.Postponed ||
                                match.Status == MatchStatus.Cancelled || match.Status == MatchStatus.Abandoned)
                            {
                                continue;
                            }

                            TimeSpan timeUntilMatch = match.MatchDate - DateTime.UtcNow;

                            // Check the database relations to see if this server tracks this match
                            bool isTracked = server.TrackedTeams.Any(t => t.TeamId == match.HomeTeamId || t.TeamId == match.AwayTeamId);

                            if (!isTracked) continue;

                            string homeName = commands.TeamAutocompleteProvider.GetTeamNameById(match.HomeTeamId);
                            string awayName = commands.TeamAutocompleteProvider.GetTeamNameById(match.AwayTeamId);

                            // --- OPENING ANNOUNCEMENT ---
                            if (timeUntilMatch.TotalDays <= 7 && timeUntilMatch.TotalHours > 1)
                            {
                                if (!announcedMatches.Contains(matchIdStr))
                                {
                                    string announcementText = $"🚨 **NEW MATCH OPEN FOR PREDICTIONS!** 🚨\n\n" +
                                                              $"⚽ **{homeName} vs {awayName}**\n" +
                                                              $"📅 {match.MatchDate:dddd, MMMM dd} at {match.MatchDate:HH:mm} UTC\n\n" +
                                                              $"Type `/predict` to submit your bet! Predictions lock exactly 1 hour before kickoff.";

                                    await targetChannel.SendMessageAsync(announcementText);

                                    // Update the CSV string
                                    announcedMatches.Add(matchIdStr);
                                    server.AnnouncedMatchesCsv = string.Join(",", announcedMatches);
                                    databaseNeedsSaving = true;
                                }
                            }

                            // --- CLOSING ANNOUNCEMENT ---
                            if (timeUntilMatch.TotalHours <= 1)
                            {
                                if (!closedMatches.Contains(matchIdStr))
                                {
                                    if (timeUntilMatch.TotalHours >= 0)
                                    {
                                        string closeText = $"🔒 **BETS ARE OFF!** 🔒\n\n" +
                                                           $"Warmups are underway for **{homeName} vs {awayName}**.\n" +
                                                           $"No more predictions allowed for this fixture.";
                                        await targetChannel.SendMessageAsync(closeText);
                                    }

                                    // Update the CSV string
                                    closedMatches.Add(matchIdStr);
                                    server.ClosedMatchesCsv = string.Join(",", closedMatches);
                                    databaseNeedsSaving = true;
                                }
                            }
                        }
                    }

                    if (databaseNeedsSaving)
                    {
                        await db.SaveChangesAsync();
                    }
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