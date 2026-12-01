using Npgsql;

internal sealed class MeasurementStore(NpgsqlDataSource? database = null)
{
    private readonly List<Datos> localReadings =
    [
        new Datos { HomeId = "home-01", DeviceId = "esp32-01", Timestamp = DateTimeOffset.Parse("2026-11-09T10:00:00Z"), ConsumptionPowerKw = 1.5, SolarProductionPowerKw = 0.8, BatteryLevelPercent = 50, BatteryPowerKw = 0.2, GridPowerKw = 0.5, ElectricityPriceEurKwh = 0.18, SystemMode = "automatic" },
        new Datos { HomeId = "home-01", DeviceId = "esp32-01", Timestamp = DateTimeOffset.Parse("2026-11-09T11:00:00Z"), ConsumptionPowerKw = 1.8, SolarProductionPowerKw = 1.2, BatteryLevelPercent = 55, BatteryPowerKw = 0.3, GridPowerKw = 0.3, ElectricityPriceEurKwh = 0.18, SystemMode = "automatic" },
        new Datos { HomeId = "home-01", DeviceId = "esp32-01", Timestamp = DateTimeOffset.Parse("2026-11-09T12:00:00Z"), ConsumptionPowerKw = 2.0, SolarProductionPowerKw = 1.5, BatteryLevelPercent = 60, BatteryPowerKw = 0.4, GridPowerKw = 0.1, ElectricityPriceEurKwh = 0.18, SystemMode = "automatic" },
    ];

    public async Task CheckConnectionAsync(CancellationToken cancellationToken)
    {
        if (database is not null)
        {
            await using var command = database.CreateCommand("""
                SELECT 1 FROM energy.energy_measurements AS measurement
                JOIN energy.devices AS device ON device.id = measurement.device_id
                LIMIT 1
                """);
            await command.ExecuteScalarAsync(cancellationToken);
        }
    }

    public async Task<IReadOnlyList<Datos>> GetHistoryAsync(int limit, CancellationToken cancellationToken)
    {
        if (database is null)
        {
            lock (localReadings)
            {
                return localReadings.OrderBy(reading => reading.Timestamp).TakeLast(limit).ToList();
            }
        }

        await using var command = database.CreateCommand("""
            SELECT device.home_id, recent.device_id, recent.timestamp,
                   recent.consumption_power_kw::double precision,
                   recent.solar_production_power_kw::double precision,
                   recent.battery_level_percent::double precision,
                   recent.battery_power_kw::double precision,
                   recent.grid_power_kw::double precision,
                   recent.electricity_price_eur_kwh::double precision,
                   recent.system_mode
            FROM (
                SELECT *
                FROM energy.energy_measurements
                ORDER BY timestamp DESC, id DESC
                LIMIT @limit
            ) AS recent
            JOIN energy.devices AS device ON device.id = recent.device_id
            ORDER BY recent.timestamp, recent.id
            """);
        command.Parameters.AddWithValue("limit", limit);

        var readings = new List<Datos>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            readings.Add(new Datos
            {
                HomeId = reader.GetString(0),
                DeviceId = reader.GetString(1),
                Timestamp = reader.GetFieldValue<DateTimeOffset>(2),
                ConsumptionPowerKw = reader.GetDouble(3),
                SolarProductionPowerKw = reader.GetDouble(4),
                BatteryLevelPercent = reader.GetDouble(5),
                BatteryPowerKw = reader.GetDouble(6),
                GridPowerKw = reader.GetDouble(7),
                ElectricityPriceEurKwh = reader.GetDouble(8),
                SystemMode = reader.GetString(9),
            });
        }
        return readings;
    }

    public async Task<bool> AddAsync(Datos reading, CancellationToken cancellationToken)
    {
        if (database is null)
        {
            lock (localReadings)
            {
                localReadings.Add(reading);
            }
            return true;
        }

        await using var command = database.CreateCommand("""
            INSERT INTO energy.energy_measurements (
                device_id, timestamp, consumption_power_kw, solar_production_power_kw,
                battery_level_percent, battery_power_kw, grid_power_kw, electricity_price_eur_kwh, system_mode
            )
            SELECT id, @timestamp, @consumption, @solar,
                   @battery_level, @battery_power, @grid_power, @price, @mode
            FROM energy.devices
            WHERE id = @device_id AND home_id = @home_id
            """);
        command.Parameters.AddWithValue("device_id", reading.DeviceId);
        command.Parameters.AddWithValue("home_id", reading.HomeId);
        command.Parameters.AddWithValue("timestamp", reading.Timestamp);
        command.Parameters.AddWithValue("consumption", reading.ConsumptionPowerKw);
        command.Parameters.AddWithValue("solar", reading.SolarProductionPowerKw);
        command.Parameters.AddWithValue("battery_level", reading.BatteryLevelPercent);
        command.Parameters.AddWithValue("battery_power", reading.BatteryPowerKw);
        command.Parameters.AddWithValue("grid_power", reading.GridPowerKw);
        command.Parameters.AddWithValue("price", reading.ElectricityPriceEurKwh);
        command.Parameters.AddWithValue("mode", reading.SystemMode);
        return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
    }
}
