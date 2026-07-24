namespace CalcioClash.config
{
    public static class DiscordBotSettings
    {
        // --- Token Budgets ---
        public const int k_DefaultSystemReserveTokens = 4000;
        public const int k_TransferWindowSystemReserve = 5200;
        public const int k_RegularSeasonSystemReserve = 5000;

        // --- API & Rate Limits ---
        public const int k_MaxApiBatchSize = 20;
        public const int k_ApiRateLimitDelayMs = 2000; 
        public const int k_HeavyApiRateLimitDelayMs = 250;
        public const int k_ApiCushionDelayMs = 50;
        public const int k_StandardApiDelayMs = 150;

        // --- Cache & Background Sweeper Limits ---
        public const int k_MaxDaysLookAheadMatches = 7;
        public const int k_LiveMatchCacheDurationHours = 1;
        public const int k_MaxSquadFetchesPerSweep = 2;
        public const int k_UrgentMatchThresholdHours = 48;
        public const int k_SlowSquadRefreshDays = 14;
        public const int k_FastSquadRefreshDays = 2;

        // --- Autocomplete Limits ---
        public const int k_MaxAutocompleteResults = 10; 
        public const int k_MaxDaysInAdvanceToPredict = 7;

        // --- match ---
        public const int k_PredictionLockoutHours = 1;
    }
}