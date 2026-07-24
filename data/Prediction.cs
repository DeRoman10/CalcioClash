using CalcioClash.database;
using System.Collections.Generic;
using System.Linq;
namespace CalcioClash.data
{
    public class Prediction
    {
        private int m_MatchId;

        private int m_HomeScore;
        private int m_AwayScore;

        private List<int> m_GoalscorerIds = new List<int>();
        private List<int> m_AssisterIds = new List<int>();
        private int? m_MvpPlayerId;

        private int? m_HomeCorners;
        private int? m_AwayCorners;
        private int? m_HomeYellowCards;
        private int? m_AwayYellowCards;
        private int? m_HomeRedCards;
        private int? m_AwayRedCards;
        private int? m_HomeTotalShots;
        private int? m_AwayTotalShots;
        private int? m_HomeFouls;
        private int? m_AwayFouls;

        public int MatchId
        {
            get { return m_MatchId; }
            set { m_MatchId = value; }
        }

        public int HomeScore
        {
            get { return m_HomeScore; }
            set { m_HomeScore = value; }
        }

        public int AwayScore
        {
            get { return m_AwayScore; }
            set { m_AwayScore = value; }
        }

        public List<int> GoalscorerIds
        {
            get { return m_GoalscorerIds; }
            set { m_GoalscorerIds = value; }
        }

        public List<int> AssisterIds
        {
            get { return m_AssisterIds; }
            set { m_AssisterIds = value; }
        }

        public int? MvpPlayerId
        {
            get { return m_MvpPlayerId; }
            set { m_MvpPlayerId = value; }
        }

        public int? HomeCorners
        {
            get { return m_HomeCorners; }
            set { m_HomeCorners = value; }
        }

        public int? AwayCorners
        {
            get { return m_AwayCorners; }
            set { m_AwayCorners = value; }
        }

        public int? HomeYellowCards
        {
            get { return m_HomeYellowCards; }
            set { m_HomeYellowCards = value; }
        }

        public int? AwayYellowCards
        {
            get { return m_AwayYellowCards; }
            set { m_AwayYellowCards = value; }
        }

        public int? HomeRedCards
        {
            get { return m_HomeRedCards; }
            set { m_HomeRedCards = value; }
        }

        public int? AwayRedCards
        {
            get { return m_AwayRedCards; }
            set { m_AwayRedCards = value; }
        }

        public int? HomeTotalShots
        {
            get { return m_HomeTotalShots; }
            set { m_HomeTotalShots = value; }
        }

        public int? AwayTotalShots
        {
            get { return m_AwayTotalShots; }
            set { m_AwayTotalShots = value; }
        }

        public int? HomeFouls
        {
            get { return m_HomeFouls; }
            set { m_HomeFouls = value; }
        }

        public int? AwayFouls
        {
            get { return m_AwayFouls; }
            set { m_AwayFouls = value; }
        }

        public static Prediction FromDatabaseModel(DbPrediction dbPrediction)
        {
            return new Prediction
            {
                MatchId = dbPrediction.MatchId,
                HomeScore = dbPrediction.HomeScore,
                AwayScore = dbPrediction.AwayScore,
                MvpPlayerId = dbPrediction.MvpPlayerId,
                HomeCorners = dbPrediction.HomeCorners,
                AwayCorners = dbPrediction.AwayCorners,
                HomeYellowCards = dbPrediction.HomeYellowCards,
                AwayYellowCards = dbPrediction.AwayYellowCards,
                HomeRedCards = dbPrediction.HomeRedCards,
                AwayRedCards = dbPrediction.AwayRedCards,
                GoalscorerIds = string.IsNullOrEmpty(dbPrediction.GoalscorerIdsCsv)
                    ? new List<int>()
                    : dbPrediction.GoalscorerIdsCsv.Split(',').Select(int.Parse).ToList(),
                AssisterIds = string.IsNullOrEmpty(dbPrediction.AssisterIdsCsv)
                    ? new List<int>()
                    : dbPrediction.AssisterIdsCsv.Split(',').Select(int.Parse).ToList()
            };
        }
    }
}