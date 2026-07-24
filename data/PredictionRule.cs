using System.Collections.Generic;

namespace CalcioClash.data
{
    public class PredictionRule
    {
        private string m_RuleName;
        private int m_BasePoints;
        private bool m_IsArrayInput;
        private int m_MaxSelections;
        private int m_PenaltyPoints;

        public PredictionRule(string i_RuleName, int i_BasePoints, bool i_IsArrayInput, int i_MaxSelections = 99, int i_PenaltyPoints = 0)
        {
            m_RuleName = i_RuleName;
            m_BasePoints = i_BasePoints;
            m_IsArrayInput = i_IsArrayInput;

            if (i_IsArrayInput)
            {
                m_MaxSelections = i_MaxSelections;
                m_PenaltyPoints = i_PenaltyPoints;
            }
            else
            {
                m_MaxSelections = 1;
                m_PenaltyPoints = 0;
            }
        }

        public string RuleName
        {
            get { return m_RuleName; }
            set { m_RuleName = value; }
        }
        public int BasePoints
        {
            get { return m_BasePoints; }
            set { m_BasePoints = value < 0 ? 0 : value; }
        }

        public bool IsArrayInput
        {
            get { return m_IsArrayInput; }
            set { m_IsArrayInput = value; }
        }

        public int MaxSelections
        {
            get { return m_MaxSelections; }
            set { m_MaxSelections = value; }
        }

        public int PenaltyPoints
        {
            get { return m_PenaltyPoints; }
            set { m_PenaltyPoints = value < 0 ? 0 : value; }
        }

        public static Dictionary<string, PredictionRule> GetDefaultRules()
        {
            var rules = new Dictionary<string, PredictionRule>();
            rules.Add("ExactScore", new PredictionRule("Exact Score", 0, false));
            rules.Add("RightResult", new PredictionRule("Right Result", 0, false));
            rules.Add("MVP", new PredictionRule("Match MVP", 0, false));
            rules.Add("TotalShots", new PredictionRule("Total Shots", 0, false));
            rules.Add("TotalFouls", new PredictionRule("Total Fouls", 0, false));
            rules.Add("YellowCards", new PredictionRule("Total Yellow Cards", 0, false));
            rules.Add("RedCards", new PredictionRule("Total Red Cards", 0, false));
            rules.Add("Corners", new PredictionRule("Total Corners", 0, false));
            rules.Add("Goalscorer", new PredictionRule("Goalscorer", 0, true, 99, 2));
            rules.Add("Assister", new PredictionRule("Assister", 0, true, 99, 2));
            return rules;
        }
    }
}