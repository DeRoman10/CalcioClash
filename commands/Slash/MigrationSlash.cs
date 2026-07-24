using System.IO;
using System.Threading.Tasks;
using System.Collections.Generic;
using CalcioClash.data;
using CalcioClash.database;
using DSharpPlus;
using DSharpPlus.Entities;
using DSharpPlus.SlashCommands;
using DSharpPlus.SlashCommands.Attributes;
using Newtonsoft.Json;
using Microsoft.EntityFrameworkCore;
using System;

namespace CalcioClash.commands
{
    public class MigrationSlash : ApplicationCommandModule
    {
        [SlashCommand("migrate_local_teams", "ADMIN ONLY: Uploads JSON teams to Neon PostgreSQL")]
        [SlashRequirePermissions(Permissions.Administrator)]
        public async Task MigrateTeamsAsync(InteractionContext i_Context)
        {
            await i_Context.CreateResponseAsync(InteractionResponseType.DeferredChannelMessageWithSource);

            string jsonFilePath = "teams_database.json";

            if (!File.Exists(jsonFilePath))
            {
                await i_Context.EditResponseAsync(new DiscordWebhookBuilder().WithContent("❌ Cannot find 'teams_database.json' file in the directory."));
                return;
            }

            string jsonText = await File.ReadAllTextAsync(jsonFilePath);

            Dictionary<int, Team> localTeams = JsonConvert.DeserializeObject<Dictionary<int, Team>>(jsonText);

            if (localTeams == null || localTeams.Count == 0)
            {
                await i_Context.EditResponseAsync(new DiscordWebhookBuilder().WithContent("⚠️ The JSON file is empty or could not be parsed."));
                return;
            }

            int addedCount = 0;

            using (var db = new CalcioDbContext())
            {
                foreach (KeyValuePair<int, Team> kvp in localTeams)
                {
                    Team teamData = kvp.Value;

                    bool teamExists = await db.Teams.AnyAsync(t => t.TeamId == teamData.Id);

                    if (!teamExists)
                    {
                        database.DBTeam newDbTeam = new database.DBTeam
                        {
                            TeamId = teamData.Id,
                            Name = teamData.Name,
                            LogoUrl = teamData.LogoUrl
                        };

                        db.Teams.Add(newDbTeam);
                        addedCount++;
                    }
                }

                await db.SaveChangesAsync();
            }

            await i_Context.EditResponseAsync(new DiscordWebhookBuilder()
                .WithContent($"✅ Migration complete! Successfully uploaded {addedCount} teams to Neon PostgreSQL."));
        }
        [SlashCommand("migrate_local_squads", "ADMIN ONLY: Uploads JSON squads to Neon")]
        [SlashRequirePermissions(Permissions.Administrator)]
        public async Task MigrateSquadsAsync(InteractionContext i_Context)
        {
            await i_Context.CreateResponseAsync(InteractionResponseType.DeferredChannelMessageWithSource);
            string jsonFilePath = "squads_database.json";

            if (!System.IO.File.Exists(jsonFilePath)) { await i_Context.EditResponseAsync(new DiscordWebhookBuilder().WithContent("File not found.")); return; }

            string jsonText = await System.IO.File.ReadAllTextAsync(jsonFilePath);
            var localSquads = Newtonsoft.Json.JsonConvert.DeserializeObject<Dictionary<int, TeamSquad>>(jsonText);

            int addedCount = 0;
            using (var db = new CalcioDbContext())
            {
                foreach (var kvp in localSquads)
                {
                    foreach (var p in kvp.Value.Players)
                    {
                        if (!await db.Players.AnyAsync(dbP => dbP.PlayerId == p.Id))
                        {
                            db.Players.Add(new DbPlayer { PlayerId = p.Id, Name = p.Name, Position = p.Position, ShirtNumber = p.ShirtNumber, TeamId = p.TeamId });
                            addedCount++;
                        }
                    }
                }
                await db.SaveChangesAsync();
            }
            await i_Context.EditResponseAsync(new DiscordWebhookBuilder().WithContent($"✅ Successfully migrated {addedCount} players to Neon!"));
        }
    }
}