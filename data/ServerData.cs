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
        private Dictionary<string, PredictionRule> m_DefaultPredictionRules = new Dictionary<string, PredictionRule>();
        public ulong ServerId
        {
            get => m_ServerId;
            set => m_ServerId = value;
        }

        public Dictionary<ulong, User> ServerUsers
        {
            get => m_ServerUsers;
            set => m_ServerUsers = value;
        }

        public List<int> FavoriteTeams
        {
            get => m_FavoriteTeams;
            set => m_FavoriteTeams = value;
        }

        public ulong PredictionChannelId
        {
            get => m_PredictionChannelId;
            set => m_PredictionChannelId = value;
        }

        public ulong LeaderboardChannelId
        {
            get => m_LeaderboardChannelId;
            set => m_LeaderboardChannelId = value;
        }

        public ulong BotUpdatesChannelId
        {
            get => m_BotUpdatesChannelId;
            set => m_BotUpdatesChannelId = value;
        }

        public Dictionary<string, PredictionRule> DefaultPredictionRules
        {
            get => m_DefaultPredictionRules;
            set => m_DefaultPredictionRules = value;
        }
    }
}
