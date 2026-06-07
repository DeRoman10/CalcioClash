using System.Collections.Generic;
using System.Threading.Tasks;
using CalcioClash.data;
using CalcioClash.logic;
using DSharpPlus;
using DSharpPlus.Entities;
using DSharpPlus.SlashCommands;

namespace CalcioClash.commands
{
    public class PredictSlash : ApplicationCommandModule
    {
        [SlashCommand("predict", "Place your prediction for an upcoming match!")]
        public async Task PredictMatchAsync(InteractionContext i_Context,
            [Option("match_id", "The ID of the match")] long i_MatchId,
            [Option("home_score", "Home team goals (REQUIRED)")] long i_HomeScore,
            [Option("away_score", "Away team goals (REQUIRED)")] long i_AwayScore,

            // --- Player Predictions plugged into your Autocomplete ---
            [Autocomplete(typeof(PlayerAutocompleteProvider))]
            [Option("goalscorers", "Comma-separated names (e.g., Dybala, Lukaku)")] string i_Goalscorers = null,

            [Autocomplete(typeof(PlayerAutocompleteProvider))]
            [Option("assisters", "Comma-separated names")] string i_Assisters = null,

            [Autocomplete(typeof(PlayerAutocompleteProvider))]
            [Option("mvp", "Match MVP name")] string i_Mvp = null,

            // --- Deep Stats ---
            [Option("home_corners", "Home team total corners")] long? i_HomeCorners = null,
            [Option("away_corners", "Away team total corners")] long? i_AwayCorners = null,
            [Option("home_yellows", "Home team yellow cards")] long? i_HomeYellows = null,
            [Option("away_yellows", "Away team yellow cards")] long? i_AwayYellows = null,
            [Option("home_reds", "Home team red cards")] long? i_HomeReds = null,
            [Option("away_reds", "Away team red cards")] long? i_AwayReds = null,
            [Option("home_shots", "Home team total shots")] long? i_HomeShots = null,
            [Option("away_shots", "Away team total shots")] long? i_AwayShots = null)
        {
            ulong serverId = i_Context.Guild.Id;
            ulong userId = i_Context.User.Id;
            int matchId = (int)i_MatchId;

            // 1. Setup Checks
            if (!Program.Servers.ContainsKey(serverId))
            {
                await i_Context.CreateResponseAsync(InteractionResponseType.ChannelMessageWithSource,
                    new DiscordInteractionResponseBuilder().WithContent("⚠️ This server hasn't been set up yet!").AsEphemeral(true));
                return;
            }

            if (!Program.Matches.UpcomingMatches.ContainsKey(matchId))
            {
                await i_Context.CreateResponseAsync(InteractionResponseType.ChannelMessageWithSource,
                    new DiscordInteractionResponseBuilder().WithContent("❌ That Match ID doesn't exist or isn't open for betting yet.").AsEphemeral(true));
                return;
            }

            ServerData serverData = Program.Servers[serverId];
            Match currentMatch = Program.Matches.UpcomingMatches[matchId];

            // 2. Initialize User
            if (!serverData.ServerUsers.ContainsKey(userId))
            {
                serverData.ServerUsers.Add(userId, new User { Id = userId, Username = i_Context.User.Username, Score = 0 });
            }
            User activeUser = serverData.ServerUsers[userId];

            // 3. Translate the comma-separated strings into Player IDs
            List<int> goalscorerIds = ParsePlayerNamesToIds(currentMatch, i_Goalscorers);
            List<int> assisterIds = ParsePlayerNamesToIds(currentMatch, i_Assisters);

            int? mvpId = null;
            List<int> mvpList = ParsePlayerNamesToIds(currentMatch, i_Mvp);
            if (mvpList.Count > 0)
            {
                mvpId = mvpList[0]; // MVP is only one player
            }

            // 4. Build the Final Prediction Object
            Prediction newPrediction = new Prediction
            {
                MatchId = matchId,
                HomeScore = (int)i_HomeScore,
                AwayScore = (int)i_AwayScore,

                GoalscorerIds = goalscorerIds,
                AssisterIds = assisterIds,
                MvpPlayerId = mvpId,

                HomeCorners = (int?)i_HomeCorners,
                AwayCorners = (int?)i_AwayCorners,
                HomeYellowCards = (int?)i_HomeYellows,
                AwayYellowCards = (int?)i_AwayYellows,
                HomeRedCards = (int?)i_HomeReds,
                AwayRedCards = (int?)i_AwayReds,
                HomeTotalShots = (int?)i_HomeShots,
                AwayTotalShots = (int?)i_AwayShots
            };

            activeUser.MatchPredictions[matchId] = newPrediction;
            activeUser.TotalPredictions += 1;
            Program.SaveDatabase();

            // 5. Build the Dynamic Confirmation Message
            string confirmationText = $"✅ **Bet placed for Match {matchId}!**\n";
            confirmationText += $"🎯 **Score:** {i_HomeScore} - {i_AwayScore}\n";

            if (i_Goalscorers != null) confirmationText += $"⚽ **Scorers:** {i_Goalscorers}\n";
            if (i_Assisters != null) confirmationText += $"👟 **Assists:** {i_Assisters}\n";
            if (i_Mvp != null) confirmationText += $"⭐ **MVP:** {i_Mvp}\n";
            if (i_HomeCorners != null || i_AwayCorners != null) confirmationText += $"⛳ **Corners:** {i_HomeCorners ?? 0} | {i_AwayCorners ?? 0}\n";
            if (i_HomeYellows != null || i_AwayYellows != null) confirmationText += $"🟨 **Yellows:** {i_HomeYellows ?? 0} | {i_AwayYellows ?? 0}\n";

            await i_Context.CreateResponseAsync(InteractionResponseType.ChannelMessageWithSource,
                new DiscordInteractionResponseBuilder().WithContent(confirmationText).AsEphemeral(true));
        }

        // --- HELPER FUNCTION: String to IDs ---
        private List<int> ParsePlayerNamesToIds(Match i_Match, string i_InputString)
        {
            List<int> foundIds = new List<int>();

            if (string.IsNullOrWhiteSpace(i_InputString))
            {
                return foundIds;
            }

            string[] names = i_InputString.Split(',');

            for (int i = 0; i < names.Length; i++)
            {
                string cleanName = names[i].Trim().ToLower();
                if (string.IsNullOrWhiteSpace(cleanName))
                {
                    continue;
                }

                // Check Home Team
                if (Program.Squads.CachedSquads.ContainsKey(i_Match.HomeTeamId))
                {
                    foreach (Player player in Program.Squads.CachedSquads[i_Match.HomeTeamId].Players)
                    {
                        if (player.Name.ToLower() == cleanName)
                        {
                            foundIds.Add(player.Id);
                            break;
                        }
                    }
                }

                // Check Away Team
                if (Program.Squads.CachedSquads.ContainsKey(i_Match.AwayTeamId))
                {
                    foreach (Player player in Program.Squads.CachedSquads[i_Match.AwayTeamId].Players)
                    {
                        if (player.Name.ToLower() == cleanName)
                        {
                            foundIds.Add(player.Id);
                            break;
                        }
                    }
                }
            }
            return foundIds;
        }
    }
}