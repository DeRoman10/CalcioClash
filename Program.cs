using System;
using System.Reflection;
using System.Threading.Tasks;
using CalcioClash.commands;
using CalcioClash.config;
using CalcioClash.logic;
using DSharpPlus;
using DSharpPlus.CommandsNext;
using DSharpPlus.EventArgs;
using DSharpPlus.Interactivity;
using DSharpPlus.Interactivity.Extensions;
using DSharpPlus.SlashCommands;

namespace CalcioClash
{
    internal class Program
    {
        // This is still needed so your CalcioDbContext knows where to connect!
        public static string DbConnectionString { get; private set; }

        private static DiscordClient m_Client;
        private static CommandsNextExtension m_Commands;
        private static FootballApiClient m_ApiClient;
        private static SquadManager m_Squads;
        private static MatchManager m_Matches;
        private static bool s_EnginesStarted = false;

        static async Task Main(string[] args)
        {
            Console.WriteLine($"Current Directory: {System.IO.Directory.GetCurrentDirectory()}");
            var jsonReader = new config.JsonReader();
            await jsonReader.ReadJSON();

            // Set the Postgres connection string from config
            DbConnectionString = jsonReader.m_neonConnection;

            var tokenLimiter = new TokenRateLimiter(jsonReader.m_tokensPerDay);

            ApiClient = new FootballApiClient(jsonReader.m_apiKey, tokenLimiter);
            Squads = new SquadManager(ApiClient);
            Matches = new MatchManager(ApiClient, Squads);

            // Initialize in-memory cache for API-Sports teams and matches
            var teamManager = new GetTeams();
            await teamManager.InitializeTeamsAsync(Matches);

            await Squads.LoadSquadsFromDatabaseAsync();

            await Matches.LoadUpcomingMatchesFromDatabaseAsync();

            var discordConfig = new DiscordConfiguration
            {
                Intents = DiscordIntents.AllUnprivileged | DiscordIntents.MessageContents,
                Token = jsonReader.m_token,
                TokenType = TokenType.Bot,
                AutoReconnect = true,
                MinimumLogLevel = Microsoft.Extensions.Logging.LogLevel.Error
            };

            Client = new DiscordClient(discordConfig);

            Client.UseInteractivity(new InteractivityConfiguration()
            {
                Timeout = TimeSpan.FromMinutes(2)
            });

            Client.Ready += Client_Ready;

            var commandConfig = new CommandsNextConfiguration()
            {
                StringPrefixes = new string[] { jsonReader.m_prefix },
                EnableMentionPrefix = true,
                EnableDms = false,
                EnableDefaultHelp = false
            };

            Commands = Client.UseCommandsNext(commandConfig);
            var slashCommandsConf = Client.UseSlashCommands();

            Commands.RegisterCommands(Assembly.GetExecutingAssembly());
            slashCommandsConf.RegisterCommands(Assembly.GetExecutingAssembly());

            await Client.ConnectAsync();
            await Task.Delay(-1);
        }

        private static Task Client_Ready(DiscordClient sender, ReadyEventArgs args)
        {
            Console.WriteLine("✅ CalcioClash Bot is connected to Discord and cache is fully loaded!");
            if (!s_EnginesStarted)
            {
                AutomatedEngine.StartEngine();
                TimekeeperEngine.StartEngine();
                s_EnginesStarted = true;
                Console.WriteLine("⚙️ Background engines successfully initialized after Discord connection.");
            }

            return Task.CompletedTask;
        }

        public static FootballApiClient ApiClient
        {
            get { return m_ApiClient; }
            set { m_ApiClient = value; }
        }

        public static SquadManager Squads
        {
            get { return m_Squads; }
            set { m_Squads = value; }
        }

        public static MatchManager Matches
        {
            get { return m_Matches; }
            set { m_Matches = value; }
        }

        public static DiscordClient Client
        {
            get { return m_Client; }
            set { m_Client = value; }
        }

        public static CommandsNextExtension Commands
        {
            get { return m_Commands; }
            set { m_Commands = value; }
        }
    }
}