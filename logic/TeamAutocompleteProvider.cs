using System.Collections.Generic;
using System.Threading.Tasks;
using DSharpPlus.Entities;
using DSharpPlus.SlashCommands;
using CalcioClash.data;
using CalcioClash.database;
using Microsoft.EntityFrameworkCore;
using System.Linq;

namespace CalcioClash.commands
{
    public class TeamAutocompleteProvider : IAutocompleteProvider
    {
        private const int k_OptionsForTeams = 10;

        public async Task<IEnumerable<DiscordAutoCompleteChoice>> Provider(AutocompleteContext i_Context)
        {
            List<DiscordAutoCompleteChoice> options = new List<DiscordAutoCompleteChoice>();
            string userInput = (i_Context.OptionValue?.ToString() ?? "").ToLower();
            ulong serverId = i_Context.Interaction.Guild.Id;

            bool filterByTracked = (i_Context.Interaction.Data.Name == "remove_server_team");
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
                    return options; // No teams tracked, return empty
            }

            foreach (Team team in Program.Matches.CachedTeams.Values)
            {
                if (filterByTracked && !trackedTeamIds.Contains(team.Id))
                {
                    continue;
                }

                if (team.Name.ToLower().Contains(userInput))
                {
                    options.Add(new DiscordAutoCompleteChoice(team.Name, team.Id.ToString()));
                }

                if (options.Count >= k_OptionsForTeams) break;
            }

            return options;
        }

        public static string GetTeamNameById(int i_TeamId)
        {
            if (Program.Matches.CachedTeams.TryGetValue(i_TeamId, out Team team))
            {
                return team.Name;
            }
            return "Unknown Team";
        }
    }
}