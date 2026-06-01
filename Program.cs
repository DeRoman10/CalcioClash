using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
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



namespace CalcioClash
{
    internal class Program
    {
        private static DiscordClient m_Client;
        private static CommandsNextExtension m_Commands;
        private static FootballApiService m_Api;
        public static Dictionary<ulong, ServerData> m_Servers = new Dictionary<ulong, ServerData>();

        static async Task Main(string[] args)
        {
            var jsonReader = new JsonReader();
            await jsonReader.ReadJSON();

            Api = new FootballApiService(jsonReader.apiKey);
            string matchData = await Api.GetLiveMatchesAsync();

            var discordConfig = new DiscordConfiguration
            {
                Intents = DiscordIntents.All,
                Token = jsonReader.token,
                TokenType = TokenType.Bot,
                AutoReconnect = true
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

        private static Task Client_Ready(DiscordClient sender, ReadyEventArgs args)
        {
            Console.WriteLine("Bot is online!");

            return Task.CompletedTask;
        }

        private static DiscordClient Client
        {
            get
            {
                return m_Client;
            }
            set
            {
                m_Client = value;
            }
        }

        private static CommandsNextExtension Commands
        {
            get
            {
                return m_Commands;
            }
            set
            {
                m_Commands = value;
            }
        }
        public static FootballApiService Api
        {
            get
            {
                return m_Api;
            }

            private set
            {
                m_Api = value;
            }
        }
        public static Dictionary<ulong, ServerData> Servers
        {
            get
            {
                return m_Servers;
            }

            private set
            {
                m_Servers = value;
            }
        }

    }
}
