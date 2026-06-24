using System.Collections.Generic;

namespace CalcioClash.data
{
    public static class SupportedLeagues
    {
        public static readonly Dictionary<int, string> Dictionary = new Dictionary<int, string>
        {
            // --- Elite Europe ---
            { 135, "Serie A (ITA)" },
            { 39, "Premier League (ENG)" },
            { 140, "La Liga (ESP)" },
            { 78, "Bundesliga (GER)" },
            { 61, "Ligue 1 (FRA)" },

            // --- Major Cups & Continental Tournaments ---
            { 1, "FIFA World Cup" },
            { 2, "UEFA Champions League" },
            { 3, "UEFA Europa League" },
            { 4, "UEFA Euros" },
            { 5, "UEFA Nations League" },
            { 6, "Africa Cup of Nations" },
            { 9, "Copa America" },
            { 11, "Copa Sudamericana" },
            { 13, "Copa Libertadores" },
            { 17, "AFC Champions League" },
            { 22, "CONCACAF Champions League" },

            // --- Global Domestic Competitions ---
            { 71, "Serie A (BRA)" },
            { 88, "Eredivisie (NED)" },
            { 94, "Primeira Liga (POR)" },
            { 106, "Ekstraklasa (POL)" },
            { 128, "Liga Profesional (ARG)" },
            { 144, "Jupiler Pro League (BEL)" },
            { 179, "Premiership (SCO)" },
            { 197, "Super League 1 (GRE)" },
            { 203, "Süper Lig (TUR)" },
            { 207, "Super League (SUI)" },
            { 218, "Bundesliga (AUT)" },
            { 253, "Major League Soccer (USA)" },
            { 262, "Liga MX (MEX)" },
            { 292, "K League 1 (KOR)" },
            { 307, "Saudi Pro League (KSA)" },
            { 351, "1. Liga (CZE)" },
            { 381, "Ligat Ha'Al (ISR)" },
            { 848, "CONMEBOL Recopa" }
        };
    }
}