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
            // Set the timer to wake up and run every 5 minutes (300,000 milliseconds)
            s_EngineTimer = new Timer(300000);
            s_EngineTimer.Elapsed += async (sender, e) => await RunCycleAsync();
            s_EngineTimer.Start();

            Console.WriteLine("⚙️ Automated Engine started! Scanning in background...");
        }

        private static async Task RunCycleAsync()
        {
            // Loop through every server that has the bot installed
            foreach (KeyValuePair<ulong, ServerData> serverKvp in Program.Servers)
            {
                ServerData serverData = serverKvp.Value;

                // If they haven't set up a prediction channel or tracked teams, skip them
                if (serverData.PredictionChannelId == 0 || serverData.FavoriteTeams.Count == 0)
                {
                    continue;
                }

                try
                {
                    DiscordChannel targetChannel = await Program.Client.GetChannelAsync(serverData.PredictionChannelId);

                    // Scan all upcoming matches in the database
                    foreach (KeyValuePair<int, Match> matchKvp in Program.Matches.UpcomingMatches)
                    {
                        Match match = matchKvp.Value;

                        // 1. Is this match happening soon? (Within 7 days)
                        TimeSpan timeUntilMatch = match.MatchDate - DateTime.UtcNow;
                        if (timeUntilMatch.TotalDays > 7 || timeUntilMatch.TotalSeconds < 0) continue;

                        // 2. Is it a team this specific server tracks?
                        bool isTracked = serverData.FavoriteTeams.Contains(match.HomeTeamId) ||
                                         serverData.FavoriteTeams.Contains(match.AwayTeamId);
                        if (!isTracked) continue;

                        // 3. Has the bot ALREADY announced this match to this server?
                        if (serverData.AnnouncedMatches.Contains(match.Id)) continue;

                        // --- POST THE ANNOUNCEMENT ---
                        string homeName = TeamAutocompleteProvider.GetTeamNameById(match.HomeTeamId);
                        string awayName = TeamAutocompleteProvider.GetTeamNameById(match.AwayTeamId);

                        string announcementText = $"🚨 **NEW MATCH OPEN FOR PREDICTIONS!** 🚨\n\n" +
                                                  $"⚽ **{homeName} vs {awayName}**\n" +
                                                  $"📅 {match.MatchDate:dddd, MMMM dd} at {match.MatchDate:HH:mm} UTC\n\n" +
                                                  $"Type `/predict` to submit your slip before kickoff!";

                        await targetChannel.SendMessageAsync(announcementText);

                        // Record that we announced it so we don't spam it again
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
    }
}