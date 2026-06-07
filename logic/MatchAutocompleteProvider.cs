using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CalcioClash.data;
using CalcioClash.commands;
using DSharpPlus.Entities;
using DSharpPlus.SlashCommands;

namespace CalcioClash.logic
{
    public class MatchAutocompleteProvider : IAutocompleteProvider
    {
        private const int k_OptionsForMatches = 25;
        private const int k_MaxDaysInAdvance = 7;

        public Task<IEnumerable<DiscordAutoCompleteChoice>> Provider(AutocompleteContext i_Context)
        {
            List<DiscordAutoCompleteChoice> options = new List<DiscordAutoCompleteChoice>();
            string userInput = (i_Context.OptionValue?.ToString() ?? "").ToLower();
            ulong serverId = i_Context.Interaction.Guild.Id;

            bool filterByTracked = (i_Context.Interaction.Data.Name == "predict");
            DateTime currentTime = DateTime.UtcNow;

            foreach (KeyValuePair<int, Match> kvp in Program.Matches.UpcomingMatches)
            {
                Match match = kvp.Value;

                TimeSpan timeUntilMatch = match.MatchDate - currentTime;

                if (timeUntilMatch.TotalDays > k_MaxDaysInAdvance || timeUntilMatch.TotalSeconds < 0)
                {
                    continue;
                }

                // --- EXISTING TRACKED TEAM FILTER ---
                if (filterByTracked)
                {
                    if (!Program.Servers.ContainsKey(serverId) || Program.Servers[serverId].FavoriteTeams == null)
                    {
                        continue;
                    }

                    bool isTrackedMatch = false;
                    foreach (int trackedTeamId in Program.Servers[serverId].FavoriteTeams)
                    {
                        if (trackedTeamId == match.HomeTeamId || trackedTeamId == match.AwayTeamId)
                        {
                            isTrackedMatch = true;
                            break;
                        }
                    }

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

                if (options.Count >= k_OptionsForMatches) break;
            }

            return Task.FromResult<IEnumerable<DiscordAutoCompleteChoice>>(options);
        }
    }
}