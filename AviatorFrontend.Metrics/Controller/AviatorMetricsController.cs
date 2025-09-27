using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using Npgsql;

namespace AviatorFrontend.Metrics.Controller;

[ApiController]
[Route("[controller]")]
public class AviatorMetricsController : ControllerBase
{
    /// <summary>
    /// Test
    /// </summary>
    /// <param name="from"></param>
    /// <param name="to"></param>
    /// <param name="limit"></param>
    /// <returns></returns>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<Dictionary<FrameType, List<Metric>>>> GetMetrics([FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] int limit = 100)
    {
        AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
        const string connectionString = "Host=192.168.168.3;Port=8812;Username=admin;Password=quest;Database=qdb;ServerCompatibilityMode=NoTypeLoading;";

        await using var dataSource = NpgsqlDataSource.Create(connectionString);

        const string sql =
            "SELECT count(value), FrameType, timestamp FROM airframes WHERE timestamp BETWEEN ($1) AND ($2) SAMPLE BY 10m FILL(0) ORDER BY timestamp DESC LIMIT ($3);";

        await using var command = dataSource.CreateCommand(sql);
        command.Parameters.Add(new NpgsqlParameter { Value = from ?? DateTime.Today - TimeSpan.FromDays(1) });
        command.Parameters.Add(new NpgsqlParameter { Value = to ?? DateTime.Today });
        command.Parameters.Add(new NpgsqlParameter { Value = limit });
        
        await using var reader = await command.ExecuteReaderAsync();

        var metrics = new List<Metric>();
        
        while (await reader.ReadAsync())
        {
            metrics.Add(new Metric()
            {
                Value = reader.GetInt64(0),
                FrameType = Enum.Parse<FrameType>(reader.GetString(1)),
                Timestamp = DateTime.SpecifyKind(reader.GetDateTime(2), DateTimeKind.Utc)
            });    
        }

        return Ok(metrics.GroupBy(b => b.FrameType).ToDictionary(k => k.Key, s => s.ToList()));
    }
}

[JsonConverter(typeof(JsonStringEnumConverter<FrameType>))]
public enum FrameType
{
    Acars,
    Vdl2,
    Hfdl,
    AeroL,
}

public class Metric
{
    public long Value { get; set; }
    public FrameType FrameType { get; set; }
    public DateTime Timestamp { get; set; }
}