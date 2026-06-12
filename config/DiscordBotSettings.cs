namespace CalcioClash.config
{
    public static class DiscordBotSettings
    {
        // --- API & Rate Limits ---
        public const int k_MaxApiBatchSize = 20;
        public const int k_ApiRateLimitDelayMs = 2000;  // Used in Engine Catch-up
        public const int k_HeavyApiRateLimitDelayMs = 6500; // Used in GetTeams initialization

        // --- Autocomplete Limits ---
        public const int k_MaxAutocompleteResults = 10; // Discord limit is 25, 10 is cleaner
        public const int k_MaxDaysInAdvanceToPredict = 7;
    }
}