namespace CalcioClash.data
{
    public class PredictionRule
    {
        private string m_RuleName;
        private int m_BasePoints;
        private bool m_IsArrayInput;
        private int m_MaxSelections = 1;

        public string RuleName
        {
            get { return m_RuleName; }
            set { m_RuleName = value; }
        }

        public int BasePoints
        {
            get { return m_BasePoints; }
            set { m_BasePoints = value; }
        }

        public bool IsArrayInput
        {
            get { return m_IsArrayInput; }
            set { m_IsArrayInput = value; }
        }

        public int MaxSelections
        {
            get { return m_MaxSelections; }
            set { m_MaxSelections = value; }
        }
    }
}