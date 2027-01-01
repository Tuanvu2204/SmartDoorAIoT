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
            // Loại bỏ cột DHT11 nếu còn (được tạo bởi seed data cũ)
            await DropColumnIfExistsAsync(conn, "SensorReadings", "Temperature");
            await DropColumnIfExistsAsync(conn, "SensorReadings", "Humidity");
            await DropColumnIfExistsAsync(conn, "Devices", "LastTemperature");
            await DropColumnIfExistsAsync(conn, "Devices", "LastHumidity");

            // Thêm cột mới
            foreach (var (table, column, definition) in additions)
            {
                if (!await ColumnExistsAsync(conn, table, column))
                {
                    using var alter = conn.CreateCommand();
                    alter.CommandText = $"ALTER TABLE \"{table}\" ADD COLUMN \"{column}\" {definition};";
                    await alter.ExecuteNonQueryAsync();
                }
            }

            // Tạo bảng BatteryTests và BatteryReadings
            await EnsureBatteryTablesAsync(conn);
        }
        finally
        {
            if (shouldClose) await conn.CloseAsync();
        }
    }

    private static async Task DropColumnIfExistsAsync(System.Data.Common.DbConnection conn, string table, string column)
    {
        if (await ColumnExistsAsync(conn, table, column))
        {
            // SQLite không hỗ trợ DROP COLUMN trong các phiên bản cũ
            // Do đó bỏ qua việc xóa, chỉ cảnh báo nếu cần thiết
            // (việc loại bỏ DHT11 chủ yếu diễn ra ở mã ứng dụng)
        }
    }

    private static async Task EnsureBatteryTablesAsync(System.Data.Common.DbConnection conn)
    {
        // Kiểm tra bảng BatteryTests tồn tại không
        if (!await TableExistsAsync(conn, "BatteryTests"))
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                CREATE TABLE BatteryTests (
                    BatteryTestId INTEGER PRIMARY KEY AUTOINCREMENT,
                    DeviceId INTEGER NOT NULL,
                    DoorId INTEGER NOT NULL,
                    BatteryName TEXT NOT NULL,
                    RatedCapacitymAh INTEGER NOT NULL,
                    MeasuredCapacitymAh INTEGER NULL,
                    DischargedCapacitymAh REAL NULL,
                    VoltageV REAL NULL,
                    DischargeCurrentA REAL NULL,
                    CutoffVoltageV REAL NULL,
                    StartTime TEXT NULL,
                    EndTime TEXT NULL,
                    RecordedAtUtc TEXT NOT NULL,
                    Status TEXT NOT NULL,
                    DataSource TEXT NOT NULL,
                    ErrorCode TEXT NULL,
                    ErrorMessage TEXT NULL,
                    CreatedByUserId INTEGER NULL,
                    Notes TEXT NULL,
                    FOREIGN KEY (DeviceId) REFERENCES Devices(DeviceId) ON DELETE RESTRICT,
                    FOREIGN KEY (DoorId) REFERENCES Doors(DoorId) ON DELETE RESTRICT,
                    FOREIGN KEY (CreatedByUserId) REFERENCES Users(UserId) ON DELETE SET NULL
                );
                CREATE INDEX IX_BatteryTests_DeviceId_RecordedAtUtc ON BatteryTests(DeviceId, RecordedAtUtc);
                CREATE INDEX IX_BatteryTests_Status ON BatteryTests(Status);
                CREATE INDEX IX_BatteryTests_DoorId ON BatteryTests(DoorId);
                CREATE INDEX IX_BatteryTests_CreatedByUserId ON BatteryTests(CreatedByUserId);
            ";
            await cmd.ExecuteNonQueryAsync();
        }

        // Kiểm tra bảng BatteryReadings tồn tại không
        if (!await TableExistsAsync(conn, "BatteryReadings"))
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                CREATE TABLE BatteryReadings (
                    BatteryReadingId INTEGER PRIMARY KEY AUTOINCREMENT,
                    BatteryTestId INTEGER NOT NULL,
                    DeviceId INTEGER NOT NULL,
                    VoltageV REAL NULL,
                    DischargeCurrentA REAL NULL,
                    AccumulatedCapacitymAh REAL NULL,
                    RecordedAtUtc TEXT NOT NULL,
                    Source TEXT NOT NULL,
                    FOREIGN KEY (BatteryTestId) REFERENCES BatteryTests(BatteryTestId) ON DELETE CASCADE,
                    FOREIGN KEY (DeviceId) REFERENCES Devices(DeviceId) ON DELETE RESTRICT
                );
                CREATE INDEX IX_BatteryReadings_BatteryTestId_RecordedAtUtc ON BatteryReadings(BatteryTestId, RecordedAtUtc);
                CREATE INDEX IX_BatteryReadings_DeviceId_RecordedAtUtc ON BatteryReadings(DeviceId, RecordedAtUtc);
            ";
            await cmd.ExecuteNonQueryAsync();
        }
    }

    private static async Task<bool> TableExistsAsync(System.Data.Common.DbConnection conn, string table)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT name FROM sqlite_master WHERE type='table' AND name=@table;";
        var param = cmd.CreateParameter();
        param.ParameterName = "@table";
        param.Value = table;
        cmd.Parameters.Add(param);
        using var reader = await cmd.ExecuteReaderAsync();
        return await reader.ReadAsync();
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

