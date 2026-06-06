namespace CalcioClash.data
{
    public class Player
    {
        private int m_Id;
        private string m_Name;
        private int m_TeamId; 
        private string m_Position;
        private int? m_ShirtNumber;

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

        public int TeamId
        {
            get { return m_TeamId; }
            set { m_TeamId = value; }
        }

        public string Position
        {
            get { return m_Position; }
            set { m_Position = value; }
        }
        public int? ShirtNumber
        {
            get { return m_ShirtNumber; }
            set { m_ShirtNumber = value; }
        }
    }
}