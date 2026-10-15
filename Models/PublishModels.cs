namespace BrokerUi.Models;

/// <summary>Broker connection parameters; bound to the "RabbitMq" section of appsettings.json.</summary>
public sealed class ConnectionSettings
{
    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 5672;
    public string UserName { get; set; } = "admin";
    public string Password { get; set; } = "admin-secret";
    public string VirtualHost { get; set; } = "/";
}

/// <summary>Everything needed for one publish operation, already validated.</summary>
public sealed class PublishRequest
{
    public required ConnectionSettings Connection { get; init; }
    public required string Exchange { get; init; }
    public required string RoutingKey { get; init; }
    public required byte[] Body { get; init; }
    public IReadOnlyDictionary<string, object?> Headers { get; init; } =
        new Dictionary<string, object?>();
    public required MessageProperties Properties { get; init; }
}

/// <summary>Basic properties in transport-neutral form; null/empty means "not set".</summary>
public sealed class MessageProperties
{
    public string? ContentType { get; init; }
    public string? ContentEncoding { get; init; }
    public bool Persistent { get; init; }
    public byte? Priority { get; init; }
    public int? ExpirationMs { get; init; }
    public string? MessageId { get; init; }
    public string? CorrelationId { get; init; }
    public string? MessageType { get; init; }
    public string? ReplyTo { get; init; }
    public string? AppId { get; init; }
    public string? UserId { get; init; }
    public long? TimestampUnixSeconds { get; init; }
}

public sealed record PublishResult(bool Success, string Detail)
{
    public static PublishResult Ok(string detail) => new(true, detail);
    public static PublishResult Fail(string detail) => new(false, detail);
}

public sealed record HistoryEntry(DateTimeOffset Time, string Destination, string? MessageType, int Bytes, bool Success, string Detail);
