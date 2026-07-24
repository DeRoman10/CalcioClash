using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CalcioClash.data;
using CalcioClash.logic;
using DSharpPlus;
using DSharpPlus.Entities;
using DSharpPlus.SlashCommands;
using CalcioClash.database;
using Microsoft.EntityFrameworkCore;
using System.Linq;

namespace CalcioClash.commands
{
    public class PredictSlash : ApplicationCommandModule
    {
        [SlashCommand("predict", "Place your prediction for an upcoming match!")]
        public async Task PredictMatchAsync(InteractionContext i_Context,
            [Autocomplete(typeof(MatchAutocompleteProvider))]
            [Option("match", "Select the match you want to predict!")] string i_MatchSelection,

            [Option("home_score", "Home team goals (REQUIRED)")] long i_HomeScore,
            [Option("away_score", "Away team goals (REQUIRED)")] long i_AwayScore,

            [Autocomplete(typeof(PlayerAutocompleteProvider))]
            [Option("goalscorers", "Start typing to search players! Use commas for multiple.")] string i_Goalscorers = null,

            [Autocomplete(typeof(PlayerAutocompleteProvider))]
            [Option("assisters", "Start typing to search players! Use commas for multiple.")] string i_Assisters = null,

            [Autocomplete(typeof(PlayerAutocompleteProvider))]
            [Option("mvp", "Start typing to search for the MVP!")] string i_Mvp = null,

            [Option("home_corners", "Home team total corners")] long? i_HomeCorners = null,
            [Option("away_corners", "Away team total corners")] long? i_AwayCorners = null,
            [Option("home_yellows", "Home team yellow cards")] long? i_HomeYellows = null,
            [Option("away_yellows", "Away team yellow cards")] long? i_AwayYellows = null,
            [Option("home_reds", "Home team red cards")] long? i_HomeReds = null,
            [Option("away_reds", "Away team red cards")] long? i_AwayReds = null,
            [Option("home_shots", "Home team total shots")] long? i_HomeShots = null,
            [Option("away_shots", "Away team total shots")] long? i_AwayShots = null,
            [Option("home_fouls", "Home team total fouls")] long? i_HomeFouls = null,
            [Option("away_fouls", "Away team total fouls")] long? i_AwayFouls = null)

        {
            ulong serverId = i_Context.Guild.Id;
            ulong userId = i_Context.User.Id;
            



            int matchId = -1;
            if (!int.TryParse(i_MatchSelection, out int parsedId))
            {
                await i_Context.CreateResponseAsync(InteractionResponseType.ChannelMessageWithSource,
                    new DiscordInteractionResponseBuilder().WithContent("❌ Invalid match selection. Please select an option from the list!").AsEphemeral(true));
                return;
            }
            matchId = parsedId;


            if (!Program.Matches.UpcomingMatches.ContainsKey(matchId))
            {
                await i_Context.CreateResponseAsync(InteractionResponseType.ChannelMessageWithSource,
                    new DiscordInteractionResponseBuilder().WithContent("❌ That match doesn't exist or isn't open for betting anymore.").AsEphemeral(true));
                return;
            }

            if (i_HomeScore < 0 || i_AwayScore < 0)
            {
                await i_Context.CreateResponseAsync(InteractionResponseType.ChannelMessageWithSource,
                    new DiscordInteractionResponseBuilder().WithContent("❌ Invalid Input: Scores cannot be negative!").AsEphemeral(true));
                return;
            }

            if (i_HomeCorners < 0 || i_AwayCorners < 0 ||
                i_HomeYellows < 0 || i_AwayYellows < 0 ||
                i_HomeReds < 0 || i_AwayReds < 0 ||
                i_HomeShots < 0 || i_AwayShots < 0 ||
                i_HomeFouls < 0 || i_AwayFouls < 0)
            {
                await i_Context.CreateResponseAsync(InteractionResponseType.ChannelMessageWithSource,
                    new DiscordInteractionResponseBuilder().WithContent("❌ Invalid Input: Stats (corners, cards, shots, fouls) cannot be negative!").AsEphemeral(true));
                return;
            }

            Match currentMatch = Program.Matches.UpcomingMatches[matchId];

            TimeSpan timeUntilMatch = currentMatch.MatchDate - DateTime.UtcNow;
            if (timeUntilMatch.TotalHours <= config.DiscordBotSettings.k_PredictionLockoutHours)
            {
                await i_Context.CreateResponseAsync(InteractionResponseType.ChannelMessageWithSource,
                    new DiscordInteractionResponseBuilder().WithContent("❌ **Too Late!** Predictions for this match locked 1 hour before kickoff.").AsEphemeral(true));
                return;
            }

            List<int> goalscorerIds = PlayerAutocompleteProvider.ParseCommaSeparatedIds(i_Goalscorers);
            List<int> assisterIds = PlayerAutocompleteProvider.ParseCommaSeparatedIds(i_Assisters);

            int? mvpId = null;
            List<int> mvpList = PlayerAutocompleteProvider.ParseCommaSeparatedIds(i_Mvp);
            if (mvpList.Count > 0)
            {
                mvpId = mvpList[0];
            }

            bool isEdit = false;

            //  a secure connection to your Neon database
            using (var db = new CalcioDbContext())
            {
                var dbServer = await db.Servers.FindAsync(serverId);
                if (dbServer == null)
                {
                    dbServer = new DbServer { ServerId = serverId };
                    db.Servers.Add(dbServer);
                }

                var profileQuery = from p in db.ServerProfiles.Include(prof => prof.Predictions)
                                   where p.ServerId == serverId && p.DiscordUserId == userId
                                   select p;

                var profile = await profileQuery.FirstOrDefaultAsync();

                if (profile == null)
                {
                    profile = new DbServerProfile
                    {
                        ServerId = serverId,
                        DiscordUserId = userId,
                        Username = i_Context.User.Username,
                        Score = 0
                    };
                    db.ServerProfiles.Add(profile);
                }

                DbPrediction activePrediction = null;
                foreach (DbPrediction pred in profile.Predictions)
                {
                    if (pred.MatchId == matchId)
                    {
                        activePrediction = pred;
                        isEdit = true;
                        break;
                    }
                }

                if (!isEdit)
                {
                    profile.TotalPredictions += 1;
                    activePrediction = new DbPrediction { MatchId = matchId, ProfileId = profile.ProfileId };
                    db.Predictions.Add(activePrediction);
                }

                activePrediction.HomeScore = (int)i_HomeScore;
                activePrediction.AwayScore = (int)i_AwayScore;

                activePrediction.GoalscorerIdsCsv = string.Join(",", goalscorerIds);
                activePrediction.AssisterIdsCsv = string.Join(",", assisterIds);
                activePrediction.MvpPlayerId = mvpId;

                activePrediction.HomeCorners = (int?)i_HomeCorners;
                activePrediction.AwayCorners = (int?)i_AwayCorners;
                activePrediction.HomeYellowCards = (int?)i_HomeYellows;
                activePrediction.AwayYellowCards = (int?)i_AwayYellows;
                activePrediction.HomeRedCards = (int?)i_HomeReds;
                activePrediction.AwayRedCards = (int?)i_AwayReds;

                activePrediction.HomeTotalShots = (int?)i_HomeShots;
                activePrediction.AwayTotalShots = (int?)i_AwayShots;
                activePrediction.HomeFouls = (int?)i_HomeFouls;
                activePrediction.AwayFouls = (int?)i_AwayFouls;

                await db.SaveChangesAsync();
            }

            string homeTeamName = TeamAutocompleteProvider.GetTeamNameById(currentMatch.HomeTeamId);
            string awayTeamName = TeamAutocompleteProvider.GetTeamNameById(currentMatch.AwayTeamId);


            string confirmationText = isEdit ? $"📝 **Prediction edited for {homeTeamName} vs {awayTeamName}!**\n"
            : $"✅ **Prediction created for {homeTeamName} vs {awayTeamName}!**\n";

            confirmationText += $"🎯 **Predicted Score:** {i_HomeScore} - {i_AwayScore}\n";

            if (goalscorerIds.Count > 0)
            {
                List<string> names = new List<string>();
                foreach (int id in goalscorerIds) names.Add(PlayerAutocompleteProvider.GetPlayerNameById(id));
                confirmationText += $"⚽ **Scorers:** {string.Join(", ", names)}\n";
            }

            if (assisterIds.Count > 0)
            {
                List<string> names = new List<string>();
                foreach (int id in assisterIds) names.Add(PlayerAutocompleteProvider.GetPlayerNameById(id));
                confirmationText += $"👟 **Assists:** {string.Join(", ", names)}\n";
            }

            if (mvpId.HasValue)
            {
                confirmationText += $"⭐ **MVP:** {PlayerAutocompleteProvider.GetPlayerNameById(mvpId.Value)}\n";
            }

            if (i_HomeCorners != null || i_AwayCorners != null) confirmationText += $"⛳ **Corners:** {i_HomeCorners ?? 0} - {i_AwayCorners ?? 0}\n";
            if (i_HomeYellows != null || i_AwayYellows != null) confirmationText += $"🟨 **Yellows:** {i_HomeYellows ?? 0} - {i_AwayYellows ?? 0}\n";
            if (i_HomeReds != null || i_AwayReds != null) confirmationText += $"🟥 **Reds:** {i_HomeReds ?? 0} - {i_AwayReds ?? 0}\n";
            if(i_HomeFouls != null || i_AwayFouls != null) confirmationText += $"🛑 **Fouls:** {i_HomeFouls ?? 0} - {i_AwayFouls ?? 0}\n";

            await i_Context.CreateResponseAsync(InteractionResponseType.ChannelMessageWithSource,
                new DiscordInteractionResponseBuilder().WithContent(confirmationText).AsEphemeral(false));
        }
    }
}