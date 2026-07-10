// ============================================================
// SpareParts.API/Controllers/BackupController.cs
// ============================================================
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace SpareParts.API.Controllers;

[ApiController]
[Route("api/backup")]
public class BackupController(IConfiguration config) : ControllerBase
{
    private string ConnStr => config.GetConnectionString("DefaultConnection")!;

    // ── GET /api/backup/list ─────────────────────────────────
    // Returns list of all backup files
    [HttpGet("list")]
    public IActionResult List()
    {
        var folder = GetBackupFolder();
        if (!Directory.Exists(folder))
            return Ok(new List<object>());

        var files = Directory.GetFiles(folder, "*.bak")
            .Select(f => new FileInfo(f))
            .OrderByDescending(f => f.CreationTime)
            .Select(f => new {
                fileName    = f.Name,
                filePath    = f.FullName,
                sizeKb      = Math.Round(f.Length / 1024.0, 1),
                createdAt   = f.CreationTime.ToString("yyyy-MM-dd HH:mm:ss")
            })
            .ToList();

        return Ok(files);
    }

    // ── POST /api/backup/create ──────────────────────────────
    // Creates a new .bak file
    [HttpPost("create")]
    public async Task<IActionResult> Create()
    {
        try
        {
            var folder   = GetBackupFolder();
            Directory.CreateDirectory(folder);

            var timestamp  = DateTime.UtcNow.ToString("yyyy-MM-dd_HH-mm-ss");
            var backupFile = Path.Combine(folder, $"SparePartsDB_{timestamp}.bak");
            var dbName     = GetDatabaseName();

            var sql = $@"
                BACKUP DATABASE [{dbName}]
                TO DISK = N'{backupFile}'
                WITH FORMAT, INIT,
                     NAME = N'{dbName}-Full Backup',
                     COMPRESSION, STATS = 10";

            using var conn = new SqlConnection(ConnStr);
            await conn.OpenAsync();
            using var cmd = new SqlCommand(sql, conn) { CommandTimeout = 300 };
            await cmd.ExecuteNonQueryAsync();

            var info = new FileInfo(backupFile);
            return Ok(new {
                message   = "تم إنشاء النسخة الاحتياطية بنجاح",
                fileName  = info.Name,
                sizeKb    = Math.Round(info.Length / 1024.0, 1),
                createdAt = info.CreationTime.ToString("yyyy-MM-dd HH:mm:ss")
            });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = $"فشل إنشاء النسخة الاحتياطية: {ex.Message}" });
        }
    }

    // ── POST /api/backup/restore ─────────────────────────────
    // Restores from a .bak file
    [HttpPost("restore")]
    public async Task<IActionResult> Restore([FromBody] RestoreDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.FileName))
            return BadRequest(new { message = "اسم الملف مطلوب" });

        var folder     = GetBackupFolder();
        var backupFile = Path.Combine(folder, dto.FileName);

        if (!System.IO.File.Exists(backupFile))
            return NotFound(new { message = "ملف النسخة الاحتياطية غير موجود" });

        // Security: only allow files inside backup folder
        var resolvedPath = Path.GetFullPath(backupFile);
        var resolvedFolder = Path.GetFullPath(folder);
        if (!resolvedPath.StartsWith(resolvedFolder))
            return BadRequest(new { message = "مسار غير صحيح" });

        try
        {
            var dbName = GetDatabaseName();

            // Step 1: set single user to drop connections
            var killSql = $@"
                ALTER DATABASE [{dbName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;";

            // Step 2: restore
            var restoreSql = $@"
                RESTORE DATABASE [{dbName}]
                FROM DISK = N'{backupFile}'
                WITH REPLACE, RECOVERY, STATS = 10;
                ALTER DATABASE [{dbName}] SET MULTI_USER;";

            // Use master database for restore
            var masterConn = ConnStr
                .Replace($"Database=SparePartsDB", "Database=master")
                .Replace($"Initial Catalog=SparePartsDB", "Initial Catalog=master");

            using var conn = new SqlConnection(masterConn);
            await conn.OpenAsync();

            using (var cmd = new SqlCommand(killSql, conn) { CommandTimeout = 60 })
            {
                try { await cmd.ExecuteNonQueryAsync(); } catch { }
            }

            using (var cmd = new SqlCommand(restoreSql, conn) { CommandTimeout = 300 })
            {
                await cmd.ExecuteNonQueryAsync();
            }

            return Ok(new { message = "تم استعادة قاعدة البيانات بنجاح. أعد تشغيل التطبيق." });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = $"فشل الاستعادة: {ex.Message}" });
        }
    }

    // ── DELETE /api/backup/{fileName} ────────────────────────
    [HttpDelete("{fileName}")]
    public IActionResult Delete(string fileName)
    {
        var folder = GetBackupFolder();
        var filePath = Path.Combine(folder, fileName);
        var resolved = Path.GetFullPath(filePath);

        if (!resolved.StartsWith(Path.GetFullPath(folder)))
            return BadRequest(new { message = "مسار غير صحيح" });

        if (!System.IO.File.Exists(filePath))
            return NotFound(new { message = "الملف غير موجود" });

        System.IO.File.Delete(filePath);
        return Ok(new { message = "تم حذف النسخة الاحتياطية" });
    }

    // ── GET /api/backup/download/{fileName} ──────────────────
    [HttpGet("download/{fileName}")]
    public IActionResult Download(string fileName)
    {
        var folder   = GetBackupFolder();
        var filePath = Path.Combine(folder, fileName);
        var resolved = Path.GetFullPath(filePath);

        if (!resolved.StartsWith(Path.GetFullPath(folder)))
            return BadRequest(new { message = "مسار غير صحيح" });

        if (!System.IO.File.Exists(filePath))
            return NotFound(new { message = "الملف غير موجود" });

        var bytes = System.IO.File.ReadAllBytes(filePath);
        return File(bytes, "application/octet-stream", fileName);
    }

    // ── Helpers ──────────────────────────────────────────────
    private static string GetBackupFolder()
    {
        // Store backups in Documents\SparePartsBackups
        var docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        return Path.Combine(docs, "SparePartsBackups");
    }

    private string GetDatabaseName()
    {
        var builder = new SqlConnectionStringBuilder(ConnStr);
        return builder.InitialCatalog.Length > 0
            ? builder.InitialCatalog
            : builder["Database"]?.ToString() ?? "SparePartsDB";
    }
}

public record RestoreDto(string FileName);
