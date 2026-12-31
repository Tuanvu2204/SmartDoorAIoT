using Microsoft.EntityFrameworkCore;

namespace SmartDoor.Web.Data;

/// <summary>
/// Nâng cấp schema SQLite cũ theo kiểu an toàn (chỉ thêm cột còn thiếu, không xóa/sửa dữ liệu).
/// </summary>
public static class SqliteSchemaUpgrader
{
    public static async Task EnsureColumnsAsync(ApplicationDbContext db)
    {
        var additions = new (string Table, string Column, string Definition)[]
        {
            ("Users", "PinHash", "TEXT NULL"),
            ("Users", "PinFailedCount", "INTEGER NOT NULL DEFAULT 0"),
            ("Users", "PinLockoutEndUtc", "TEXT NULL"),
            ("Devices", "LastDistanceCm", "REAL NULL"),
            ("SensorReadings", "DistanceCm", "REAL NULL"),
            ("SystemSettings", "DoorOpenThresholdSeconds", "INTEGER NOT NULL DEFAULT 60"),
            ("SystemSettings", "PrimaryDoorId", "INTEGER NULL"),
            ("SystemSettings", "SeedVersion", "TEXT NULL"),
            ("SystemSettings", "SeedCompletedAtUtc", "TEXT NULL")
        };

        var conn = db.Database.GetDbConnection();
        var shouldClose = conn.State != System.Data.ConnectionState.Open;
        if (shouldClose) await conn.OpenAsync();
        try
        {
            foreach (var (table, column, definition) in additions)
            {
                if (!await ColumnExistsAsync(conn, table, column))
                {
                    using var alter = conn.CreateCommand();
                    alter.CommandText = $"ALTER TABLE \"{table}\" ADD COLUMN \"{column}\" {definition};";
                    await alter.ExecuteNonQueryAsync();
                }
            }
        }
        finally
        {
            if (shouldClose) await conn.CloseAsync();
        }
    }

    private static async Task<bool> ColumnExistsAsync(System.Data.Common.DbConnection conn, string table, string column)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = $"PRAGMA table_info(\"{table}\");";
        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            if (string.Equals(reader.GetString(1), column, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }
}

