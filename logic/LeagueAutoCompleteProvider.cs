using System.Collections.Generic;
using System.Threading.Tasks;
using CalcioClash.data;
using DSharpPlus.Entities;
using DSharpPlus.SlashCommands;

namespace CalcioClash.logic
{
    public class LeagueAutocompleteProvider : IAutocompleteProvider
    {
        private const int k_OptionsLimit = 10;

        public Task<IEnumerable<DiscordAutoCompleteChoice>> Provider(AutocompleteContext i_Context)
        {
            List<DiscordAutoCompleteChoice> options = new List<DiscordAutoCompleteChoice>();
            string userInput = (i_Context.OptionValue?.ToString() ?? "").ToLower();

            foreach (KeyValuePair<int, string> league in SupportedLeagues.Dictionary)
            {
                if (league.Value.ToLower().Contains(userInput))
                {
                    options.Add(new DiscordAutoCompleteChoice(league.Value, league.Key.ToString()));
                }

                if (options.Count >= k_OptionsLimit) break;
            }

            return Task.FromResult<IEnumerable<DiscordAutoCompleteChoice>>(options);
        }
    }
}