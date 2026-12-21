using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace CareerPath.Data;

// Creates the CareerPath database and loads the schema + sample data on first start.
public static class DbInitializer
{
    public static async Task RunAsync(string connectionString, string sqlDir, ILogger logger)
    {
        var target = new SqlConnectionStringBuilder(connectionString);
        var dbName = target.InitialCatalog;
        var master = new SqlConnectionStringBuilder(connectionString) { InitialCatalog = "master" };

        for (var attempt = 1; attempt <= 40; attempt++)
        {
            try
            {
                await using (var c = new SqlConnection(master.ConnectionString))
                {
                    await c.OpenAsync();
                    await using var cmd = c.CreateCommand();
                    cmd.CommandText = $"IF DB_ID(N'{dbName}') IS NULL CREATE DATABASE [{dbName}]";
                    await cmd.ExecuteNonQueryAsync();
                }

                await using var db = new SqlConnection(target.ConnectionString);
                await db.OpenAsync();
                await using (var check = db.CreateCommand())
                {
                    check.CommandText = "SELECT OBJECT_ID(N'dbo.Users')";
                    if (await check.ExecuteScalarAsync() is not DBNull and not null)
                    {
                        logger.LogInformation("Database already initialised.");
                        return;
                    }
                }

                foreach (var file in new[] { "CreateTables.sql", "InsertData.sql" })
                {
                    var text = await File.ReadAllTextAsync(Path.Combine(sqlDir, file));
                    text = Regex.Replace(text, @"^\s*create database .*?;\s*$", "", RegexOptions.IgnoreCase | RegexOptions.Multiline);
                    text = Regex.Replace(text, @"^\s*use\s+\w+\s*;?\s*$", "", RegexOptions.IgnoreCase | RegexOptions.Multiline);
                    foreach (var batch in Regex.Split(text, @"^\s*go\s*$", RegexOptions.IgnoreCase | RegexOptions.Multiline))
                    {
                        if (string.IsNullOrWhiteSpace(batch)) continue;
                        await using var cmd = db.CreateCommand();
                        cmd.CommandText = batch;
                        cmd.CommandTimeout = 120;
                        await cmd.ExecuteNonQueryAsync();
                    }
                }
                logger.LogInformation("Database created and seeded.");
                return;
            }
            catch (Exception ex)
            {
                logger.LogWarning("DB init attempt {Attempt} failed: {Message}", attempt, ex.Message);
                await Task.Delay(5000);
            }
        }
    }
}
