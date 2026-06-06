using System.Collections.Generic;
using System.Threading.Tasks;
using DSharpPlus.Entities;
using DSharpPlus.SlashCommands;
using CalcioClash.data;

namespace CalcioClash.commands
{
    public class TeamAutocompleteProvider : IAutocompleteProvider
    {
        private int k_optionsForTeams = 10;
        public Task<IEnumerable<DiscordAutoCompleteChoice>> Provider(AutocompleteContext i_Context)
        {
            List<DiscordAutoCompleteChoice> options = new List<DiscordAutoCompleteChoice>();
            string userInput = (i_Context.OptionValue?.ToString() ?? "").ToLower();
            ulong serverId = i_Context.Interaction.Guild.Id;

            bool filterByTracked = (i_Context.Interaction.Data.Name == "remove_server_team");

            foreach (Team team in Program.Api.CachedTeams)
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

                if (options.Count >= k_optionsForTeams) break;
            }

            return Task.FromResult<IEnumerable<DiscordAutoCompleteChoice>>(options);
        }
    }
}