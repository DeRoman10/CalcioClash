using CalcioClash.commands;
using CalcioClash.config;
using CalcioClash.data;
using CalcioClash.database;
using DSharpPlus.Entities;
using DSharpPlus.SlashCommands;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using System.Linq;

namespace CalcioClash.logic
{
    public class MatchAutocompleteProvider : IAutocompleteProvider
    {
        // ADDED 'async' HERE
        public async Task<IEnumerable<DiscordAutoCompleteChoice>> Provider(AutocompleteContext i_Context)
        {
            List<DiscordAutoCompleteChoice> options = new List<DiscordAutoCompleteChoice>();
            string userInput = (i_Context.OptionValue?.ToString() ?? "").ToLower();
            ulong serverId = i_Context.Interaction.Guild.Id;

            bool filterByTracked = (i_Context.Interaction.Data.Name == "predict");
            DateTime currentTime = DateTime.UtcNow;

            // --- EXISTING TRACKED TEAM FILTER (Pulled out of the loop for efficiency!) ---
            List<int> trackedTeamIds = new List<int>();
            if (filterByTracked)
            {
                using (var db = new CalcioDbContext())
                {
                    trackedTeamIds = await db.ServerTeams
                                             .Where(st => st.ServerId == serverId)
                                             .Select(st => st.TeamId)
                                             .ToListAsync();
                }

                if (trackedTeamIds.Count == 0)
                    return options; // No teams tracked, return empty immediately
            }

            foreach (KeyValuePair<int, Match> kvp in Program.Matches.UpcomingMatches)
            {
                Match match = kvp.Value;

                TimeSpan timeUntilMatch = match.MatchDate - currentTime;

                if (timeUntilMatch.TotalDays > DiscordBotSettings.k_MaxDaysInAdvanceToPredict || timeUntilMatch.TotalSeconds < 0)
                {
                    continue;
                }

                if (filterByTracked)
                {
                    bool isTrackedMatch = trackedTeamIds.Contains(match.HomeTeamId) || trackedTeamIds.Contains(match.AwayTeamId);

                    if (!isTrackedMatch)
                    {
                        continue;
                    }
                }

                string homeTeamName = TeamAutocompleteProvider.GetTeamNameById(match.HomeTeamId);
                string awayTeamName = TeamAutocompleteProvider.GetTeamNameById(match.AwayTeamId);

                string matchDateString = match.MatchDate.ToString("dd/MM");
                string matchTitle = homeTeamName + " vs " + awayTeamName + " (" + matchDateString + ")";

                if (matchTitle.ToLower().Contains(userInput))
                {
                    options.Add(new DiscordAutoCompleteChoice(matchTitle, match.Id.ToString()));
                }

                if (options.Count >= DiscordBotSettings.k_MaxAutocompleteResults) break;
            }

            // REMOVED Task.FromResult because the method is now async
            return options;
        }
    }
}