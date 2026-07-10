// ============================================================
// SpareParts.Application/Services/AutoBackupService.cs
// Runs as a background service — auto backup every 24 hours
// Keeps only the last 7 backups automatically
// ============================================================
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace SpareParts.Application.Services;

public class AutoBackupService(
    IConfiguration config,
    ILogger<AutoBackupService> logger) : BackgroundService
{
    private readonly TimeSpan _interval    = TimeSpan.FromHours(24);
    private const    int      MaxBackups   = 7;   // keep last 7 days
    private string ConnStr => config.GetConnectionString("DefaultConnection")!;

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        logger.LogInformation("[AutoBackup] Service started. Interval: {h}h", _interval.TotalHours);

        // Wait 2 minutes after startup before first backup attempt
        await Task.Delay(TimeSpan.FromMinutes(2), ct);

        while (!ct.IsCancellationRequested)
        {
            try
            {
                await CreateBackupAsync();
                CleanOldBackups();
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "[AutoBackup] Backup failed");
            }

            await Task.Delay(_interval, ct);
        }
    }

    private async Task CreateBackupAsync()
    {
        var folder    = GetBackupFolder();
        Directory.CreateDirectory(folder);

        var timestamp  = DateTime.UtcNow.ToString("yyyy-MM-dd_HH-mm-ss");
        var backupFile = Path.Combine(folder, $"AUTO_{timestamp}.bak");
        var dbName     = GetDatabaseName();

        var sql = $@"
            BACKUP DATABASE [{dbName}]
            TO DISK = N'{backupFile}'
            WITH FORMAT, INIT,
                 NAME = N'Auto Backup {timestamp}',
                 COMPRESSION";

        using var conn = new SqlConnection(ConnStr);
        await conn.OpenAsync();
        using var cmd = new SqlCommand(sql, conn) { CommandTimeout = 300 };
        await cmd.ExecuteNonQueryAsync();

        var size = new FileInfo(backupFile).Length / 1024.0;
        logger.LogInformation("[AutoBackup] ✅ Created: {file} ({size:F1} KB)", backupFile, size);
    }

    private void CleanOldBackups()
    {
        var folder = GetBackupFolder();
        if (!Directory.Exists(folder)) return;

        var files = Directory.GetFiles(folder, "AUTO_*.bak")
            .Select(f => new FileInfo(f))
            .OrderByDescending(f => f.CreationTime)
            .ToList();

        // Delete files beyond the max limit
        foreach (var file in files.Skip(MaxBackups))
        {
            try
            {
                file.Delete();
                logger.LogInformation("[AutoBackup] 🗑 Deleted old backup: {name}", file.Name);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "[AutoBackup] Failed to delete: {name}", file.Name);
            }
        }
    }

    private static string GetBackupFolder()
    {
        var docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        return Path.Combine(docs, "SparePartsBackups");
    }

    private string GetDatabaseName()
    {
        var b = new SqlConnectionStringBuilder(ConnStr);
        return b.InitialCatalog.Length > 0 ? b.InitialCatalog : "SparePartsDB";
    }
}
