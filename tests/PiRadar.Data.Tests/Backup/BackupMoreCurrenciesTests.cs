using System.IO.Compression;
using System.Text.Json;
using PiRadar.Core.Backup;
using PiRadar.Core.Domain;
using PiRadar.Data.Backup;
using PiRadar.Data.Migrations;
using PiRadar.Data.Repositories;
using PiRadar.Data.Tests.Repositories;
using SQLite;

namespace PiRadar.Data.Tests.Backup;

public class BackupMoreCurrenciesTests
{
    private const string Password = "respaldo seguro";
    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;

    private static BackupService Service(TempHost temp) => new(temp.Host, temp.Clock) { Iterations = 1000 };

    [Fact]
    public void Latest_schema_is_3()
    {
        Assert.Equal(3, Migrator.LatestVersion);
    }

    [Fact]
    public async Task Round_trip_keeps_euro_and_yen_transactions_and_the_currencies_setting()
    {
        await using var source = await TempHost.OpenAsync();
        var category = (await new CategoryRepository(source.Host).GetAllAsync()).First(c => c.Kind == TransactionType.Expense).Id;
        var transactions = new TransactionRepository(source.Host, source.Clock);
        await transactions.AddAsync(TestData.Expense(category, 1250, currency: Currency.EUR));
        await transactions.AddAsync(TestData.Expense(category, 1280, currency: Currency.JPY));
        var settings = new SettingsRepository(source.Host);
        await settings.SetCurrenciesInUseAsync([Currency.COP, Currency.EUR, Currency.JPY]);
        await using var target = await TempHost.OpenAsync();

        var file = await Service(source).ExportAsync(Password, Ct);
        await Service(target).RestoreAsync(await Service(target).OpenAsync(file, Password, Ct), Ct);

        var restored = await new TransactionRepository(target.Host, target.Clock).QueryAsync(new TransactionFilter());
        Assert.Contains(restored, t => t.Amount == new Money(1250, Currency.EUR));
        Assert.Contains(restored, t => t.Amount == new Money(1280, Currency.JPY));
        Assert.Equal(
            [Currency.COP, Currency.EUR, Currency.JPY],
            await new SettingsRepository(target.Host).GetCurrenciesInUseAsync());
    }

    [Fact]
    public async Task Backup_of_schema_2_restores_and_runs_migration_3()
    {
        SQLitePCL.Batteries_V2.Init();
        BackupDocument document;
        using (var old = new SQLiteConnection(new SQLiteConnectionString(":memory:", storeDateTimeAsTicks: true)))
        {
            old.Execute("PRAGMA foreign_keys = ON");
            Migrator.MigrateTo(old, 2);
            old.Execute(
                """
                INSERT INTO "Transactions" ("Id","Type","AmountMinor","Currency","OccurredAt","CategoryId","Source","CreatedAt","UpdatedAt")
                VALUES ('11111111-1111-1111-1111-111111111111', 1, 5000, 'COP', 637000000000000000, 1, 1, 637000000000000000, 637000000000000000)
                """);
            document = new BackupDocument
            {
                SchemaVersion = 2,
                CreatedAt = new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc),
                Tables = TableDump.DumpAll(old).ToDictionary(p => p.Key, p => p.Value),
            };
        }

        var json = JsonSerializer.Serialize(document, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
        using var output = new MemoryStream();
        using (var gzip = new GZipStream(output, CompressionLevel.Fastest))
        {
            gzip.Write(System.Text.Encoding.UTF8.GetBytes(json));
        }

        var file = BackupCrypto.Encrypt(output.ToArray(), Password, 2, iterations: 1000);
        await using var target = await TempHost.OpenAsync();

        await Service(target).RestoreAsync(await Service(target).OpenAsync(file, Password, Ct), Ct);

        var db = target.Host.Database.Connection;
        Assert.Equal(3, await db.ExecuteScalarAsync<int>("PRAGMA user_version"));
        Assert.Equal(1, await db.ExecuteScalarAsync<int>("""SELECT count(*) FROM "Transactions" """));
    }
}
