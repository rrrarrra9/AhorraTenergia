using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Diagnostics;
using System.Text.Json;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();

if (builder.Configuration["PORT"] is { Length: > 0 } port)
{
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");
}

var connectionString = builder.Configuration.GetConnectionString("Energy");
var requiresAuthentication = !string.IsNullOrWhiteSpace(builder.Configuration["Telemetry:Token"]);
var hasDatabase = !string.IsNullOrWhiteSpace(connectionString);
if (builder.Configuration.GetValue<bool>("CloudDeployment") && !hasDatabase)
{
    throw new InvalidOperationException("CloudDeployment requires ConnectionStrings__Energy.");
}

if (hasDatabase)
{
    if (!requiresAuthentication)
    {
        throw new InvalidOperationException("Persistent telemetry requires Telemetry__Token.");
    }

    builder.Services.AddSingleton(_ => NpgsqlDataSource.Create(connectionString!));
}

builder.Services.AddSingleton<MeasurementStore>();
if (requiresAuthentication)
{
    builder.Services.AddAuthentication(TelemetryBearerHandler.SchemeName)
        .AddScheme<AuthenticationSchemeOptions, TelemetryBearerHandler>(
            TelemetryBearerHandler.SchemeName, _ => { });
    builder.Services.AddAuthorization();
}

var app = builder.Build();
app.UseExceptionHandler(new ExceptionHandlerOptions
{
    StatusCodeSelector = exception => exception is NpgsqlException { IsTransient: true } or TimeoutException
        ? StatusCodes.Status503ServiceUnavailable
        : StatusCodes.Status500InternalServerError
});

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

if (Directory.Exists(app.Environment.WebRootPath))
{
    app.UseDefaultFiles();
    app.UseStaticFiles();
}

app.MapGet("/api/health", async (MeasurementStore store, CancellationToken cancellationToken) =>
{
    await store.CheckConnectionAsync(cancellationToken);
    return Results.Ok(new { status = "ok" });
});

app.MapGet("/api/energy/current", async (MeasurementStore store, CancellationToken cancellationToken) =>
{
    var readings = await store.GetHistoryAsync(1, cancellationToken);
    return readings.Count == 0 ? Results.NotFound() : Results.Ok(readings[0]);
});

app.MapGet("/api/energy/history", async (HttpRequest request, MeasurementStore store, CancellationToken cancellationToken) =>
{
    const int maxLimit = 200;
    int limit = 20;
    if (request.Query.TryGetValue("limit", out var requestedLimit) &&
        (requestedLimit.Count != 1 || !int.TryParse(requestedLimit.ToString(), out limit) || limit < 1 || limit > maxLimit))
    {
        return Results.BadRequest(new { error = $"limit debe estar entre 1 y {maxLimit}." });
    }

    return Results.Ok(await store.GetHistoryAsync(limit, cancellationToken));
});

var telemetry = app.MapPost("/api/telemetry", async (JsonElement json, MeasurementStore store, CancellationToken cancellationToken) =>
{
    //comprobamos que el JSON tenga todos los datos de la placa
    if (json.ValueKind != JsonValueKind.Object ||
        !json.TryGetProperty("homeId", out JsonElement home) || home.ValueKind != JsonValueKind.String ||
        !json.TryGetProperty("deviceId", out JsonElement device) || device.ValueKind != JsonValueKind.String ||
        !json.TryGetProperty("timestamp", out JsonElement fecha) || fecha.ValueKind != JsonValueKind.String ||
        !json.TryGetProperty("consumptionPowerKw", out JsonElement consumo) || consumo.ValueKind != JsonValueKind.Number || !consumo.TryGetDouble(out double consumoValor) || !double.IsFinite(consumoValor) ||
        !json.TryGetProperty("solarProductionPowerKw", out JsonElement solar) || solar.ValueKind != JsonValueKind.Number || !solar.TryGetDouble(out double solarValor) || !double.IsFinite(solarValor) ||
        !json.TryGetProperty("batteryLevelPercent", out JsonElement bateria) || bateria.ValueKind != JsonValueKind.Number || !bateria.TryGetDouble(out double bateriaValor) || !double.IsFinite(bateriaValor) ||
        !json.TryGetProperty("batteryPowerKw", out JsonElement potenciaBateria) || potenciaBateria.ValueKind != JsonValueKind.Number || !potenciaBateria.TryGetDouble(out double potenciaBateriaValor) || !double.IsFinite(potenciaBateriaValor) ||
        !json.TryGetProperty("gridPowerKw", out JsonElement red) || red.ValueKind != JsonValueKind.Number || !red.TryGetDouble(out double redValor) || !double.IsFinite(redValor))
        return Results.BadRequest();

    string? homeId = home.GetString();
    string? deviceId = device.GetString();
    string? fechaTexto = fecha.GetString();

    //comprobamos el dispositivo, la fecha UTC y los valores recibidos
    if (string.IsNullOrWhiteSpace(homeId) || string.IsNullOrWhiteSpace(deviceId) ||
        homeId != "home-01" || deviceId != "esp32-01" ||
        fechaTexto == null || !fechaTexto.Contains('T') ||
        !(fechaTexto.EndsWith("Z") || fechaTexto.EndsWith("+00:00")) ||
        !fecha.TryGetDateTimeOffset(out DateTimeOffset timestamp) || timestamp.Offset != TimeSpan.Zero ||
        consumoValor < 0 || solarValor < 0 || bateriaValor < 0 || bateriaValor > 100)
        return Results.BadRequest();

    //el precio y el modo solo los establece el backend
    foreach (JsonProperty propiedad in json.EnumerateObject())
    {
        if (propiedad.Name.Equals("electricityPriceEurKwh", StringComparison.OrdinalIgnoreCase) ||
            propiedad.Name.Equals("systemMode", StringComparison.OrdinalIgnoreCase))
            return Results.BadRequest();
    }

    var medicion = new Datos
    {
        HomeId = homeId, DeviceId = deviceId, Timestamp = timestamp,
        ConsumptionPowerKw = consumoValor, SolarProductionPowerKw = solarValor,
        BatteryLevelPercent = bateriaValor, BatteryPowerKw = potenciaBateriaValor,
        GridPowerKw = redValor, ElectricityPriceEurKwh = 0.18, SystemMode = "automatic"
    };

    if (!await store.AddAsync(medicion, cancellationToken))
    {
        return Results.StatusCode(StatusCodes.Status403Forbidden);
    }

    return Results.Created("/api/energy/current", medicion);
});

if (requiresAuthentication)
{
    telemetry.RequireAuthorization();
}

app.Run();
