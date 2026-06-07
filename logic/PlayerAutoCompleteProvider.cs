using System.Collections.Generic;
using System.Threading.Tasks;
using CalcioClash.data;
using DSharpPlus.Entities;
using DSharpPlus.SlashCommands;

namespace CalcioClash.logic
{
    public class PlayerAutocompleteProvider : IAutocompleteProvider
    {
        private const int k_OptionsForPlayers = 10;

        public Task<IEnumerable<DiscordAutoCompleteChoice>> Provider(AutocompleteContext i_Context)
        {
            string userInput = i_Context.OptionValue?.ToString() ?? "";
            string[] parts = userInput.Split(',');
            string currentSearchTerm = parts[parts.Length - 1].Trim().ToLower();
            string baseString = GetBaseString(parts);
            int matchId = ExtractMatchIdFromContext(i_Context);

            List<string> rosterNames = FetchRosterNames(matchId);

            List<DiscordAutoCompleteChoice> options = BuildFilteredChoices(rosterNames, currentSearchTerm, baseString);

            return Task.FromResult<IEnumerable<DiscordAutoCompleteChoice>>(options);
        }

        private string GetBaseString(string[] i_Parts)
        {
            string baseString = "";
            for (int i = 0; i < i_Parts.Length - 1; i++)
            {
                baseString += i_Parts[i].Trim() + ", ";
            }
            return baseString;
        }

        private int ExtractMatchIdFromContext(AutocompleteContext i_Context)
        {
            foreach (DiscordInteractionDataOption option in i_Context.Options)
            {
                if (option.Name == "match_id")
                {
                    if (long.TryParse(option.Value?.ToString(), out long parsedMatchId))
                    {
                        return (int)parsedMatchId;
                    }
                    break;
                }
            }
            return -1;
        }

        private List<string> FetchRosterNames(int i_MatchId)
        {
            List<string> rosterNames = new List<string>();

            if (i_MatchId != -1 && Program.Matches.UpcomingMatches.ContainsKey(i_MatchId))
            {
                Match currentMatch = Program.Matches.UpcomingMatches[i_MatchId];

                if (Program.Squads.CachedSquads.ContainsKey(currentMatch.HomeTeamId))
                {
                    foreach (Player player in Program.Squads.CachedSquads[currentMatch.HomeTeamId].Players)
                    {
                        rosterNames.Add(player.Name);
                    }
                }

                if (Program.Squads.CachedSquads.ContainsKey(currentMatch.AwayTeamId))
                {
                    foreach (Player player in Program.Squads.CachedSquads[currentMatch.AwayTeamId].Players)
                    {
                        rosterNames.Add(player.Name);
                    }
                }
            }
            else
            {
                foreach (KeyValuePair<int, TeamSquad> kvp in Program.Squads.CachedSquads)
                {
                    foreach (Player player in kvp.Value.Players)
                    {
                        rosterNames.Add(player.Name);
                    }
                }
            }

            return rosterNames;
        }

        private List<DiscordAutoCompleteChoice> BuildFilteredChoices(List<string> i_RosterNames, string i_SearchTerm, string i_BaseString)
        {
            List<DiscordAutoCompleteChoice> options = new List<DiscordAutoCompleteChoice>();
            List<string> addedNames = new List<string>(); // Used to prevent duplicates

            foreach (string playerName in i_RosterNames)
            {
                if (playerName.ToLower().Contains(i_SearchTerm))
                {
                    bool alreadyAdded = false;
                    foreach (string added in addedNames)
                    {
                        if (added == playerName)
                        {
                            alreadyAdded = true;
                            break;
                        }
                    }

                    if (!alreadyAdded)
                    {
                        addedNames.Add(playerName);
                        string finalChoiceString = i_BaseString + playerName;
                        options.Add(new DiscordAutoCompleteChoice(finalChoiceString, finalChoiceString));

                        if (options.Count >= k_OptionsForPlayers)
                        {
                            break; // Stop once we hit the Discord UI limit
                        }
                    }
                }
            }
            return options;
        }
    }
}