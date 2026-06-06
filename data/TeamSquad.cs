using System;
using System.Collections.Generic;

namespace CalcioClash.data
{
    public class TeamSquad
    {
        private DateTime m_LastUpdated;
        private List<Player> m_Players = new List<Player>();

        public DateTime LastUpdated
        {
            get { return m_LastUpdated; }
            set { m_LastUpdated = value; }
        }

        public List<Player> Players
        {
            get { return m_Players; }
            set { m_Players = value; }
        }
    }
}