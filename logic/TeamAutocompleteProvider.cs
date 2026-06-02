using System.Collections.Generic;
using System.Threading.Tasks;
using DSharpPlus.Entities;
using DSharpPlus.SlashCommands;

namespace CalcioClash.commands
{
    public class TeamAutocompleteProvider : IAutocompleteProvider
    {
        public Task<IEnumerable<DiscordAutoCompleteChoice>> Provider(AutocompleteContext i_Context)
        {
            List<DiscordAutoCompleteChoice> options = new List<DiscordAutoCompleteChoice>();

            string userInput = i_Context.OptionValue.ToString().ToLower();


            foreach (string team in Program.Api.CachedTeamNames)
            {
                if (team.ToLower().Contains(userInput))
                {
                    options.Add(new DiscordAutoCompleteChoice(team, team));

                    if (options.Count >= 10)
                    {
                        break;
                    }
                }
            }

            return Task.FromResult<IEnumerable<DiscordAutoCompleteChoice>>(options);
        }
    }
}
