using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CalcioClash.commands;
using CalcioClash.config;
using CalcioClash.data;
using DSharpPlus;
using DSharpPlus.CommandsNext;
using DSharpPlus.EventArgs;
using DSharpPlus.Interactivity;
using DSharpPlus.Interactivity.Extensions;



namespace CalcioClash
{
    internal class Program
    {
        private static DiscordClient m_Client;
        private static CommandsNextExtension m_Commands;
        private static FootballApiService m_Api;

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
            Client.Ready += ClientReady;

            var commandConfig = new CommandsNextConfiguration()
            {
                StringPrefixes = new string[] { jsonReader.prefix },
                EnableMentionPrefix = true,
                EnableDms = true,
                EnableDefaultHelp = false
            };

            Commands = Client.UseCommandsNext(commandConfig);
            Commands.RegisterCommands<Leaderboard>();

            await Client.ConnectAsync();
            await Task.Delay(-1); // keep running until the program is closed

        }

        private static DiscordClient Client
        {
            get { return m_Client; }
            set { m_Client = value; }
        }

        private static CommandsNextExtension Commands
        {
            get
            {
                return m_Commands;
            }
            set 
            { m_Commands = value; }
        }
        public static FootballApiService Api
        {
            get { return m_Api; }
            private set { m_Api = value; } 
        }
        private static Task ClientReady (DiscordClient i_send , ReadyEventArgs i_args)
        {
            return Task.CompletedTask;
        }
    } 
}
