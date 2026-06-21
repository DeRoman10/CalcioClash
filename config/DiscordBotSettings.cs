namespace CalcioClash.config
{
    public static class DiscordBotSettings
    {
        // --- Token Budgets ---
        public const int k_DefaultSystemReserveTokens = 40;
        public const int k_TransferWindowSystemReserve = 52;
        public const int k_RegularSeasonSystemReserve = 32;

        // --- API & Rate Limits ---
        public const int k_MaxApiBatchSize = 20;
        public const int k_ApiRateLimitDelayMs = 2000; 
        public const int k_HeavyApiRateLimitDelayMs = 6500;
        public const int k_ApiCushionDelayMs = 500;
        public const int k_StandardApiDelayMs = 1000;

        // --- Cache & Background Sweeper Limits ---
        public const int k_MaxDaysLookAheadMatches = 4;
        public const int k_LiveMatchCacheDurationHours = 2;
        public const int k_MaxSquadFetchesPerSweep = 2;
        public const int k_UrgentMatchThresholdHours = 48;
        public const int k_SlowSquadRefreshDays = 14;
        public const int k_FastSquadRefreshDays = 2;

        // --- Autocomplete Limits ---
        public const int k_MaxAutocompleteResults = 10; 
        public const int k_MaxDaysInAdvanceToPredict = 7;

        // --- match ---
        public const int k_PredictionLockoutHours = 2;
    }
}