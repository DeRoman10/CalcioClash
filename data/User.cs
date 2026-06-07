using System.Collections.Generic;

namespace CalcioClash.data
{
    public class User
    {
        private ulong m_Id;
        private string m_UserName;
        private int m_score;
        private int m_TotalPredictions;
        private int m_ExactScoresGuessed;

        private Dictionary<int, Prediction> m_MatchPredictions = new Dictionary<int, Prediction>();

        public ulong Id
        {
            get { return m_Id; }
            set { m_Id = value; }
        }

        public string Username
        {
            get { return m_UserName; }
            set { m_UserName = value; }
        }

        public int Score
        {
            get { return m_score; }
            set { m_score = value; }
        }

        public int TotalPredictions
        {
            get { return m_TotalPredictions; }
            set { m_TotalPredictions = value; }
        }

        public int ExactScoresGuessed
        {
            get { return m_ExactScoresGuessed; }
            set { m_ExactScoresGuessed = value; }
        }

        public Dictionary<int, Prediction> MatchPredictions
        {
            get { return m_MatchPredictions; }
            set { m_MatchPredictions = value; }
        }
    }
}