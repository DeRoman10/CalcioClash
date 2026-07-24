using System;
using System.Collections.Generic;
using CalcioClash.data;

namespace CalcioClash.logic
{
    public static class PointsCalc
    {
        public static int CalculatePredictionScore(Prediction i_Prediction, Match i_ActualMatch, Dictionary<string, PredictionRule> i_Rules)
        {
            if (i_ActualMatch.Status != MatchStatus.FullTime &&
                i_ActualMatch.Status != MatchStatus.AfterExtraTime &&
                i_ActualMatch.Status != MatchStatus.AfterPenalties)
            {
                return 0; // Match isn't over yet
            }

            int totalSlipPoints = 0;

            bool exactScoreGuessed = (i_Prediction.HomeScore == i_ActualMatch.HomeScore &&
                                      i_Prediction.AwayScore == i_ActualMatch.AwayScore);

            if (i_Rules.TryGetValue("ExactScore", out PredictionRule exactRule) && exactRule.BasePoints > 0)
            {
                if (exactScoreGuessed)
                {
                    totalSlipPoints += exactRule.BasePoints;
                }
            }

            if (i_Rules.TryGetValue("RightResult", out PredictionRule resultRule) && resultRule.BasePoints > 0)
            {
                if (!exactScoreGuessed)
                {
                    int actualOutcome = GetMatchOutcome((int)i_ActualMatch.HomeScore, (int)i_ActualMatch.AwayScore);
                    int predictedOutcome = GetMatchOutcome(i_Prediction.HomeScore, i_Prediction.AwayScore);

                    if (actualOutcome == predictedOutcome)
                    {
                        totalSlipPoints += resultRule.BasePoints;
                    }
                }
            }

            if (i_Rules.TryGetValue("MVP", out PredictionRule mvpRule) && mvpRule.BasePoints > 0 && i_Prediction.MvpPlayerId != null)
            {
                if (i_Prediction.MvpPlayerId == i_ActualMatch.MvpPlayerId)
                {
                    totalSlipPoints += mvpRule.BasePoints;
                }
            }

            totalSlipPoints += EvaluateSingleStatRule(i_Rules, "YellowCards",
                                                     (i_Prediction.HomeYellowCards ?? 0) + (i_Prediction.AwayYellowCards ?? 0),
                                                     (i_ActualMatch.HomeYellowCards ?? 0) + (i_ActualMatch.AwayYellowCards ?? 0));

            totalSlipPoints += EvaluateSingleStatRule(i_Rules, "RedCards",
                                                     (i_Prediction.HomeRedCards ?? 0) + (i_Prediction.AwayRedCards ?? 0),
                                                     (i_ActualMatch.HomeRedCards ?? 0) + (i_ActualMatch.AwayRedCards ?? 0));

            totalSlipPoints += EvaluateSingleStatRule(i_Rules, "Corners",
                                                     (i_Prediction.HomeCorners ?? 0) + (i_Prediction.AwayCorners ?? 0),
                                                     (i_ActualMatch.HomeCorners ?? 0) + (i_ActualMatch.AwayCorners ?? 0));

            totalSlipPoints += EvaluateSingleStatRule(i_Rules, "TotalShots",
                                                     (i_Prediction.HomeTotalShots ?? 0) + (i_Prediction.AwayTotalShots ?? 0),
                                                     (i_ActualMatch.HomeTotalShots ?? 0) + (i_ActualMatch.AwayTotalShots ?? 0));

            totalSlipPoints += EvaluateSingleStatRule(i_Rules, "TotalFouls",
                                                     (i_Prediction.HomeFouls ?? 0) + (i_Prediction.AwayFouls ?? 0),
                                                     (i_ActualMatch.HomeFouls ?? 0) + (i_ActualMatch.AwayFouls ?? 0));

            if (i_Rules.TryGetValue("Goalscorer", out PredictionRule goalRule) && goalRule.BasePoints > 0 && i_Prediction.GoalscorerIds.Count > 0)
            {
                int hits = 0;
                int misses = 0;
                List<int> actualGoalsLeft = new List<int>(i_ActualMatch.GoalscorerIds);

                foreach (int predictedId in i_Prediction.GoalscorerIds)
                {
                    if (actualGoalsLeft.Contains(predictedId))
                    {
                        hits++;
                        actualGoalsLeft.Remove(predictedId);
                    }
                    else
                    {
                        misses++;
                    }
                }

                int goalPoints = (hits * goalRule.BasePoints) - (misses * goalRule.PenaltyPoints);
                totalSlipPoints += Math.Max(0, goalPoints); // Cleaner way to prevent negative points
            }

            if (i_Rules.TryGetValue("Assister", out PredictionRule assistRule) && assistRule.BasePoints > 0 && i_Prediction.AssisterIds.Count > 0)
            {
                int hits = 0;
                int misses = 0;
                List<int> actualAssistsLeft = new List<int>(i_ActualMatch.AssisterIds);

                foreach (int predictedId in i_Prediction.AssisterIds)
                {
                    if (actualAssistsLeft.Contains(predictedId))
                    {
                        hits++;
                        actualAssistsLeft.Remove(predictedId);
                    }
                    else
                    {
                        misses++;
                    }
                }

                int assistPoints = (hits * assistRule.BasePoints) - (misses * assistRule.PenaltyPoints);
                totalSlipPoints += Math.Max(0, assistPoints);
            }

            return totalSlipPoints;
        }

        private static int GetMatchOutcome(int i_HomeGoals, int i_AwayGoals)
        {
            if (i_HomeGoals > i_AwayGoals) return 1;
            if (i_AwayGoals > i_HomeGoals) return 2;
            return 0;
        }

        private static int EvaluateSingleStatRule(Dictionary<string, PredictionRule> i_Rules, string i_RuleKey, int? i_PredictedValue, int? i_ActualValue)
        {
            if (i_Rules.ContainsKey(i_RuleKey) && i_PredictedValue != null && i_ActualValue != null)
            {
                if (i_PredictedValue == i_ActualValue)
                {
                    return i_Rules[i_RuleKey].BasePoints;
                }
            }
            return 0;
        }
    }
}