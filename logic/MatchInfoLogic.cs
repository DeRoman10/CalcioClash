using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CalcioClash.commands;
using CalcioClash.data;
using DSharpPlus.Entities;
using Newtonsoft.Json.Linq;


namespace CalcioClash.logic
{
    public static class MatchInfoLogic
    {
        public static async Task<(DiscordEmbedBuilder Embed, string ErrorMessage)> GenerateMatchInfoEmbedAsync(int i_MatchId)
        {
            if (!Program.Matches.UpcomingMatches.ContainsKey(i_MatchId))
            {
                return (null, "❌ Invalid match selection or match is no longer tracked.");
            }

            Match match = Program.Matches.UpcomingMatches[i_MatchId];
            string homeName = TeamAutocompleteProvider.GetTeamNameById(match.HomeTeamId);
            string awayName = TeamAutocompleteProvider.GetTeamNameById(match.AwayTeamId);

            List<string> homeAbsences = new List<string>();
            List<string> awayAbsences = new List<string>();

            // Make the live API call using your existing client
            string rawJson = await Program.ApiClient.GetRawJsonAsync($"injuries?fixture={i_MatchId}");
            if (!string.IsNullOrEmpty(rawJson))
            {
                try
                {
                    JObject parsedJson = JObject.Parse(rawJson);
                    JToken responseArray = parsedJson["response"];

                    if (responseArray != null && responseArray.HasValues)
                    {
                        foreach (JToken item in responseArray)
                        {
                            int teamId = (int)item["team"]["id"];
                            string playerName = item["player"]["name"].ToString();
                            string reason = item["player"]["reason"]?.ToString() ?? "Unknown";

                            string formattedAbsence = $"• {playerName} *( {reason} )*";

                            if (teamId == match.HomeTeamId)
                                homeAbsences.Add(formattedAbsence);
                            else if (teamId == match.AwayTeamId)
                                awayAbsences.Add(formattedAbsence);
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"⚠️ Failed to parse injury data for match {i_MatchId}: {ex.Message}");
                }
            }

            string statusString = match.Status == MatchStatus.NotStarted
                ? $"⏳ Kickoff: <t:{((DateTimeOffset)match.MatchDate).ToUnixTimeSeconds()}:F>"
                : $"Live Status: {match.Status}";

            string scoreString = (match.HomeScore.HasValue && match.AwayScore.HasValue)
                ? $"{match.HomeScore} - {match.AwayScore}"
                : "v";

            string homeMissingStr = homeAbsences.Count > 0 ? string.Join("\n", homeAbsences) : "✅ Fully Fit Squad";
            string awayMissingStr = awayAbsences.Count > 0 ? string.Join("\n", awayAbsences) : "✅ Fully Fit Squad";

            var embed = new DiscordEmbedBuilder()
                .WithTitle($"⚽ {homeName} {scoreString} {awayName}")
                .WithColor(DiscordColor.SpringGreen)
                .WithDescription(statusString)
                .AddField($"🏥 {homeName} Absences", homeMissingStr, true)
                .AddField($"🏥 {awayName} Absences", awayMissingStr, true)
                .WithTimestamp(DateTime.UtcNow);

            return (embed, null);
        }
    }
}