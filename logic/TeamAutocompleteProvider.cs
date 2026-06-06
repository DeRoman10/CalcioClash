using System.Collections.Generic;
using System.Threading.Tasks;
using DSharpPlus.Entities;
using DSharpPlus.SlashCommands;
using CalcioClash.data;

namespace CalcioClash.commands
{
    public class TeamAutocompleteProvider : IAutocompleteProvider
    {
        // Added the 'const' keyword here to match the k_ prefix convention!
        private const int k_OptionsForTeams = 10;

        public Task<IEnumerable<DiscordAutoCompleteChoice>> Provider(AutocompleteContext i_Context)
        {
            List<DiscordAutoCompleteChoice> options = new List<DiscordAutoCompleteChoice>();
            string userInput = (i_Context.OptionValue?.ToString() ?? "").ToLower();
            ulong serverId = i_Context.Interaction.Guild.Id;

            bool filterByTracked = (i_Context.Interaction.Data.Name == "remove_server_team");

            // Pointing to your newly encapsulated MatchManager data
            foreach (Team team in Program.Matches.CachedTeams)
            {
                if (filterByTracked)
                {
                    if (!Program.Servers.ContainsKey(serverId) || !Program.Servers[serverId].FavoriteTeams.Contains(team.Id))
                    {
                        continue;
                    }
                }

                if (team.Name.ToLower().Contains(userInput))
                {
                    options.Add(new DiscordAutoCompleteChoice(team.Name, team.Id.ToString()));
                }

                if (options.Count >= k_OptionsForTeams) break;
            }

            return Task.FromResult<IEnumerable<DiscordAutoCompleteChoice>>(options);
        }
    }
}