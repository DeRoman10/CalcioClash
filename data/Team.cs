namespace CalcioClash.data
{
    public class Team
    {
        private int m_Id;
        private string m_Name;
        private string m_LogoUrl;

        public int Id
        {
            get { return m_Id; }
            set { m_Id = value; }
        }

        public string Name
        {
            get { return m_Name; }
            set { m_Name = value; }
        }

        public string LogoUrl
        {
            get { return m_LogoUrl; }
            set { m_LogoUrl = value; }
        }
    }
}