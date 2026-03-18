using StackExchange.Redis;

namespace DriverService.Infrastructure;

public class RedisDriverRepository(IConnectionMultiplexer redis)
{
    private readonly IDatabase _db = redis.GetDatabase();

    public async Task SetAvailableAsync(Guid driverId, string driverName)
        => await _db.StringSetAsync($"driver:{driverId}:name", driverName);

    public async Task SetUnavailableAsync(Guid driverId)
        => await _db.KeyDeleteAsync($"driver:{driverId}:name");

    // Returns first available driver or null
    public async Task<(Guid DriverId, string DriverName)?> FindAvailableAsync()
    {
        var server = redis.GetServer(redis.GetEndPoints().First());
        await foreach (var key in server.KeysAsync(pattern: "driver:*:name"))
        {
            var name = await _db.StringGetAsync(key);
            if (name.HasValue)
            {
                var driverId = Guid.Parse(key.ToString().Split(':')[1]);
                return (driverId, name!);
            }
        }
        return null;
    }
}
