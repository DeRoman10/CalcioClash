using System;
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

            int matchId = ExtractMatchIdFromContext(i_Context);
            List<Player> roster = FetchRoster(matchId);

            string baseDisplayString = "";
            string baseValueString = "";

            HashSet<int> selectedPlayerIds = new HashSet<int>();

            for (int i = 0; i < parts.Length - 1; i++)
            {
                string partName = parts[i].Trim();
                baseDisplayString += partName + ", ";

                Player foundPlayer = roster.Find(p => p.Name.Equals(partName, StringComparison.OrdinalIgnoreCase));
                if (foundPlayer != null)
                {
                    baseValueString += foundPlayer.Id + ",";
                    selectedPlayerIds.Add(foundPlayer.Id); 
                }
                else
                {
                    baseValueString += partName + ",";
                }
            }

            List<DiscordAutoCompleteChoice> options = new List<DiscordAutoCompleteChoice>();
            int count = 0;

            foreach (Player player in roster)
            {
                if (!selectedPlayerIds.Contains(player.Id) && player.Name.ToLower().Contains(currentSearchTerm))
                {
                    string displayName = baseDisplayString + player.Name;
                    string displayValue = baseValueString + player.Id.ToString();

                    options.Add(new DiscordAutoCompleteChoice(displayName, displayValue));

                    count++;
                    if (count >= k_OptionsForPlayers) break;
                }
            }
            return Task.FromResult<IEnumerable<DiscordAutoCompleteChoice>>(options);
        }

        private int ExtractMatchIdFromContext(AutocompleteContext i_Context)
        {
            foreach (DiscordInteractionDataOption option in i_Context.Options)
            {
                if (option.Name == "match_id")
                {
                    if (int.TryParse(option.Value?.ToString(), out int parsedId))
                    {
                        return parsedId;
                    }
                }
            }
            return -1;
        }

        public static List<int> ParseCommaSeparatedIds(string i_InputString)
        {
            List<int> foundIds = new List<int>();

            if (string.IsNullOrWhiteSpace(i_InputString))
            {
                return foundIds;
            }

            string[] idStrings = i_InputString.Split(',');

            for (int i = 0; i < idStrings.Length; i++)
            {
                if (int.TryParse(idStrings[i].Trim(), out int parsedId))
                {
                    foundIds.Add(parsedId);
                }
            }

            return foundIds;
        }

        public static string GetPlayerNameById(int i_PlayerId)
        {
            foreach (var squad in Program.Squads.CachedSquads.Values)
            {
                foreach (var player in squad.Players)
                {
                    if (player.Id == i_PlayerId)
                    {
                        return player.Name;
                    }
                }
            }
            return "Unknown Player";
        }

        private List<Player> FetchRoster(int i_MatchId)
        {
            List<Player> roster = new List<Player>();

            if (i_MatchId != -1 && Program.Matches.UpcomingMatches.ContainsKey(i_MatchId))
            {
                Match currentMatch = Program.Matches.UpcomingMatches[i_MatchId];

                if (Program.Squads.CachedSquads.ContainsKey(currentMatch.HomeTeamId))
                {
                    foreach (Player player in Program.Squads.CachedSquads[currentMatch.HomeTeamId].Players)
                        roster.Add(player);
                }

                if (Program.Squads.CachedSquads.ContainsKey(currentMatch.AwayTeamId))
                {
                    foreach (Player player in Program.Squads.CachedSquads[currentMatch.AwayTeamId].Players)
                        roster.Add(player);
                }
            }
            else
            {
                foreach (KeyValuePair<int, TeamSquad> kvp in Program.Squads.CachedSquads)
                {
                    foreach (Player player in kvp.Value.Players)
                        roster.Add(player);
                }
            }
            return roster;
        }
    }
}