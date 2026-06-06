using System;
using System.Collections.Generic;
using System.IO; // Required for reading/writing the DB file
using System.Reflection;
using System.Threading.Tasks;
using Newtonsoft.Json; // Required for serializing your DB to JSON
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

namespace CalcioClash
{
    internal class Program
    {
        private static DiscordClient m_Client;
        private static CommandsNextExtension m_Commands;
        private static FootballApiClient m_ApiClient;
        private static SquadManager m_Squads;
        private static MatchManager m_Matches;

        public static Dictionary<ulong, ServerData> m_Servers = new Dictionary<ulong, ServerData>();

        private static readonly string r_DatabaseFilePath = "calcioclash_database.json";

        static async Task Main(string[] args)
        {
            var jsonReader = new config.JsonReader();
            await jsonReader.ReadJSON();

            LoadDatabase();

            ApiClient = new FootballApiClient(jsonReader.apiKey);
            Squads = new SquadManager(ApiClient);
            Matches = new MatchManager(ApiClient, Squads);

            var teamManager = new GetTeams();
            await teamManager.InitializeTeamsAsync(Matches);
            FixDatabaseSortLocally();


            var discordConfig = new DiscordConfiguration
            {
                Intents = DiscordIntents.All,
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

        public static void FixDatabaseSortLocally()
        {
            string path = "teams_database.json";

            if (File.Exists(path))
            {
                string json = File.ReadAllText(path);


                List<Team> teams = JsonConvert.DeserializeObject<List<Team>>(json);

                teams.Sort((a, b) => a.Name.CompareTo(b.Name));

                File.WriteAllText(path, JsonConvert.SerializeObject(teams, Formatting.Indented));

                Console.WriteLine("✅ Database successfully sorted locally. 0 API calls used!");
            }
        }

        public static void SaveDatabase()
        {
            string json = JsonConvert.SerializeObject(m_Servers, Formatting.Indented);
            File.WriteAllText(r_DatabaseFilePath, json);
        }

        private static Task Client_Ready(DiscordClient sender, ReadyEventArgs args)
        {
            Console.WriteLine("CalcioClash Bot is connected and ready!");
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