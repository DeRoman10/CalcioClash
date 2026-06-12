using System;
using System.Collections.Generic;

namespace CalcioClash.data
{
    public class Match
    {
        //  Core Match Info 
        private int m_Id;
        private int m_HomeTeamId;
        private int m_AwayTeamId;
        private DateTime m_MatchDate;
        private MatchStatus m_Status; 

        //  Core Scores 
        private int? m_HomeScore;
        private int? m_AwayScore;

        //  player Events 
        private List<int> m_GoalscorerIds = new List<int>();
        private List<int> m_AssisterIds = new List<int>();
        private int? m_MvpPlayerId;

        // Deep Statistics (Team Level)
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

        // extra datamembers
        private DateTime? m_FinalWhistleDetectedAt = null;

        //  Core Properties 
        public int Id
        {
            get { return m_Id; }
            set { m_Id = value; }
        }

        public int HomeTeamId
        {
            get { return m_HomeTeamId; }
            set { m_HomeTeamId = value; }
        }

        public int AwayTeamId
        {
            get { return m_AwayTeamId; }
            set { m_AwayTeamId = value; }
        }

        public DateTime MatchDate
        {
            get { return m_MatchDate; }
            set { m_MatchDate = value; }
        }

        public MatchStatus Status
        {
            get { return m_Status; }
            set { m_Status = value; }
        }

        public int? HomeScore
        {
            get { return m_HomeScore; }
            set
            {
                if (value.HasValue && value.Value < 0)
                {
                    m_HomeScore = 0;
                }
                else
                {
                    m_HomeScore = value;
                }
            }
        }

        public int? AwayScore
        {
            get { return m_AwayScore; }
            set
            {
                if (value.HasValue && value.Value < 0)
                {
                    m_AwayScore = 0;
                }
                else
                {
                    m_AwayScore = value;
                }
            }
        }

        //  Player Event Properties 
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

        //  Statistics Properties 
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

        public DateTime? FinalWhistleDetectedAt
        {
            get { return m_FinalWhistleDetectedAt; }
            set { m_FinalWhistleDetectedAt = value; }
        }

    }
}