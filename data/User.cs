using System;

namespace CalcioClash.data
{
    public class User
    {
        private ulong m_Id;
        private string m_UserName;
        private int m_score;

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
    }
}