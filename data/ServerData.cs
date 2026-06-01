using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CalcioClash.data;

namespace CalcioClash.data
{

    public class ServerData
    {
        public ulong m_ServerId;
        public Dictionary<ulong, User> m_ServerUsers = new Dictionary<ulong, User>();
        public List<string> m_FavoriteTeams  = new List<string>();
        public ulong ServerId
        {
            get
            {
                return m_ServerId;
            }
            set
            {
                m_ServerId = value;
            }
        }
        public Dictionary<ulong, User> ServerUsers
        {
            get
            {
                return m_ServerUsers;
            }
            set
            {
                m_ServerUsers = value; 
            }
        }

        public List<string> FavoriteTeams
        {
            get
            {
                return m_FavoriteTeams;
            }
            set
            {
                m_FavoriteTeams = value;
            }
        }
    }
}
