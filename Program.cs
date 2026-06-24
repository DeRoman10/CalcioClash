using System;
using System.Collections.Generic;
using System.IO; // Required for reading/writing the DB file
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using CalcioClash.commands;
using CalcioClash.config;
using CalcioClash.data;
using CalcioClash.logic;
using DSharpPlus;
using DSharpPlus.CommandsNext;
using DSharpPlus.EventArgs;
using DSharpPlus.Interactivity;
using DSharpPlus.Interactivity.Extensions;
using DSharpPlus.SlashCommands;
using Newtonsoft.Json; // Required for serializing your DB to JSON

namespace CalcioClash
{
    internal class Program
    {
        private static DiscordClient m_Client;
        private static CommandsNextExtension m_Commands;
        private static FootballApiClient m_ApiClient;
        private static SquadManager m_Squads;
        private static MatchManager m_Matches;
        private static bool s_EnginesStarted = false;


        private static readonly SemaphoreSlim s_DatabaseLock = new SemaphoreSlim(1, 1);

        public static Dictionary<ulong, ServerData> m_Servers = new Dictionary<ulong, ServerData>();

        private static readonly string r_DatabaseFilePath = "calcioclash_database.json";

        static async Task Main(string[] args)
        {
            var jsonReader = new config.JsonReader();
            await jsonReader.ReadJSON();

            var tokenLimiter = new TokenRateLimiter(jsonReader.tokensPerDay);

            ApiClient = new FootballApiClient(jsonReader.apiKey , tokenLimiter);
            Squads = new SquadManager(ApiClient);
            Matches = new MatchManager(ApiClient, Squads);

            LoadDatabase();
            

            var teamManager = new GetTeams();
            await teamManager.InitializeTeamsAsync(Matches);

            var discordConfig = new DiscordConfiguration
            {
                Intents = DiscordIntents.AllUnprivileged | DiscordIntents.MessageContents,
                Token = jsonReader.token,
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
                StringPrefixes = new string[] { jsonReader.prefix },
                EnableMentionPrefix = true,
                EnableDms = false,
                EnableDefaultHelp = true
            };

            Commands = Client.UseCommandsNext(commandConfig);
            var slashCommandsConf = Client.UseSlashCommands();


            Commands.RegisterCommands(Assembly.GetExecutingAssembly());
            slashCommandsConf.RegisterCommands(Assembly.GetExecutingAssembly());

            await Client.ConnectAsync();
            await Task.Delay(-1);
        }


        public static void LoadDatabase()
        {
            if (File.Exists(r_DatabaseFilePath))
            {
                string json = File.ReadAllText(r_DatabaseFilePath);
                m_Servers = JsonConvert.DeserializeObject<Dictionary<ulong, ServerData>>(json)
                            ?? new Dictionary<ulong, ServerData>();

                Console.WriteLine("Database loaded from hard drive!");
            }
            else
            {
                Console.WriteLine("No existing database found. A new one will be created.");
            }
        }

        public static async Task SaveDatabase()
        {
            //  wait in the queue until the file is free
            await s_DatabaseLock.WaitAsync();
            try
            {
                string json = JsonConvert.SerializeObject(m_Servers, Formatting.Indented);
                string tempFilePath = r_DatabaseFilePath + ".tmp";

                File.WriteAllText(tempFilePath, json);
                if (File.Exists(r_DatabaseFilePath))
                {
                    File.Delete(r_DatabaseFilePath);
                }
                File.Move(tempFilePath, r_DatabaseFilePath);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ CRITICAL DATABASE SAVE ERROR: {ex.Message}");
            }
            finally
            {
                // release the lock so the next save in the queue can go
                s_DatabaseLock.Release();
            }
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

        public static Dictionary<ulong, ServerData> Servers
        {
            get { return m_Servers; }
            private set { m_Servers = value; }
        }
    }
}