using System.Collections.Generic;

namespace CalcioClash.data
{
    public class ServerData
    {
        private ulong m_ServerId;
        private Dictionary<ulong, User> m_ServerUsers = new Dictionary<ulong, User>();
        private List<int> m_FavoriteTeams = new List<int>();

        private ulong m_PredictionChannelId;
        private ulong m_LeaderboardChannelId;
        private ulong m_BotUpdatesChannelId;

        private Dictionary<string, PredictionRule> m_PredictionRules = new Dictionary<string, PredictionRule>();
        private HashSet<int> m_AnnouncedResults = new HashSet<int>();
        private HashSet<int> m_AnnouncedMatches = new HashSet<int>();
        private HashSet<int> m_ClosedMatches = new HashSet<int>();

        public ServerData()
        {
            InitializeDefaultRules();
        }

        private void InitializeDefaultRules()
        {
            m_PredictionRules.Add("ExactScore", new PredictionRule("Exact Score", 0, false));
            m_PredictionRules.Add("RightResult", new PredictionRule("Right Result", 0, false));
            m_PredictionRules.Add("MVP", new PredictionRule("Match MVP", 0, false));
            m_PredictionRules.Add("YellowCards", new PredictionRule("Total Yellow Cards", 0, false));
            m_PredictionRules.Add("RedCards", new PredictionRule("Total Red Cards", 0, false));
            m_PredictionRules.Add("Corners", new PredictionRule("Total Corners", 0, false));
            m_PredictionRules.Add("Goalscorer", new PredictionRule("Goalscorer", 0, true, 99, 2));
            m_PredictionRules.Add("Assister", new PredictionRule("Assister", 0, true, 99, 2));
        }

        public ulong ServerId
        {
            get { return m_ServerId; }
            set { m_ServerId = value; }
        }

        public Dictionary<ulong, User> ServerUsers
        {
            get { return m_ServerUsers; }
            set { m_ServerUsers = value; }
        }

        public List<int> FavoriteTeams
        {
            get { return m_FavoriteTeams; }
            set { m_FavoriteTeams = value; }
        }

        public ulong PredictionChannelId
        {
            get { return m_PredictionChannelId; }
            set { m_PredictionChannelId = value; }
        }

        public ulong LeaderboardChannelId
        {
            get { return m_LeaderboardChannelId; }
            set { m_LeaderboardChannelId = value; }
        }

        public ulong BotUpdatesChannelId
        {
            get { return m_BotUpdatesChannelId; }
            set { m_BotUpdatesChannelId = value; }
        }
        public Dictionary<string, PredictionRule> PredictionRules
        {
            get { return m_PredictionRules; }
            set { m_PredictionRules = value; }
        }
        public HashSet<int> AnnouncedResults
        {
            get
            {
                if (m_AnnouncedResults == null) m_AnnouncedResults = new HashSet<int>();
                return m_AnnouncedResults;
            }
            set { m_AnnouncedResults = value; }
        }


        public HashSet<int> AnnouncedMatches
        {
            get
            {
                if (m_AnnouncedMatches == null) m_AnnouncedMatches = new HashSet<int>();
                return m_AnnouncedMatches;
            }
            set { m_AnnouncedMatches = value; }
        }

        public HashSet<int> ClosedMatches
        {
            get
            {
                if (m_ClosedMatches == null) m_ClosedMatches = new HashSet<int>();
                return m_ClosedMatches;
            }
            set { m_ClosedMatches = value; }
        }
    }
}