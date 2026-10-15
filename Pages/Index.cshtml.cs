using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using BrokerUi.Models;
using BrokerUi.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;

namespace BrokerUi.Pages;

public class IndexModel : PageModel
{
    private static readonly string[] HeaderTypesList = ["string", "number", "boolean"];

    private readonly IRabbitMqPublisher _publisher;
    private readonly MessageHistory _history;
    private readonly ConnectionSettings _defaults;

    public IndexModel(
        IRabbitMqPublisher publisher,
        MessageHistory history,
        MessageTypeCatalog messageTypes,
        IOptions<ConnectionSettings> defaults)
    {
        _publisher = publisher;
        _history = history;
        _defaults = defaults.Value;
        MessageTypeNames = messageTypes.Names;
        MessageTypeSkeletons = messageTypes.Skeletons;
    }

    // Destination
    [BindProperty] public string ExchangeName { get; set; } = "";
    [BindProperty] public string RoutingKey { get; set; } = "";

    // Payload
    [BindProperty] public string? MessageTypeClass { get; set; }
    [BindProperty] public string Payload { get; set; } = "";

    // Headers — parallel arrays bound from the repeated row inputs
    [BindProperty] public string[] HeaderKeys { get; set; } = [];
    [BindProperty] public string[] HeaderValues { get; set; } = [];
    [BindProperty] public string[] HeaderTypes { get; set; } = [];

    // Properties
    [BindProperty] public string ContentType { get; set; } = "application/json";
    [BindProperty] public string ContentEncoding { get; set; } = "";
    [BindProperty] public string DeliveryMode { get; set; } = "persistent";
    [BindProperty] public string Priority { get; set; } = "";
    [BindProperty] public string ExpirationMs { get; set; } = "";
    [BindProperty] public string MessageId { get; set; } = "";
    [BindProperty] public string CorrelationId { get; set; } = "";
    [BindProperty] public string MessageType { get; set; } = "";
    [BindProperty] public string ReplyTo { get; set; } = "";
    [BindProperty] public string AppId { get; set; } = "";
    [BindProperty] public string UserId { get; set; } = "";
    [BindProperty] public bool TimestampNow { get; set; } = true;
    [BindProperty] public string TimestampManual { get; set; } = "";

    public PublishResult? Result { get; private set; }
    public List<string> ValidationErrors { get; private set; } = [];
    public IReadOnlyList<HistoryEntry> History => _history.Latest();
    public static string[] HeaderTypeOptions => HeaderTypesList;

    /// <summary>Concrete BrokerMessage subclass names for the message-type dropdown.</summary>
    public IReadOnlyList<string> MessageTypeNames { get; }
    /// <summary>Class name → JSON payload skeleton, consumed by the page script.</summary>
    public IReadOnlyDictionary<string, string> MessageTypeSkeletons { get; }

    public void OnGet()
    {
        Payload = "{\n  \"message\": \"hello\"\n}";
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        // The model binder converts empty form values to null for strings — normalize
        // everything back so the rest of the code can assume non-null.
        ExchangeName ??= ""; RoutingKey ??= "";
        MessageTypeClass ??= "";
        Payload ??= "";
        HeaderKeys ??= []; HeaderValues ??= []; HeaderTypes ??= [];
        ContentType ??= ""; ContentEncoding ??= ""; DeliveryMode ??= "persistent";
        Priority ??= ""; ExpirationMs ??= ""; MessageId ??= ""; CorrelationId ??= "";
        MessageType ??= ""; ReplyTo ??= ""; AppId ??= ""; UserId ??= "";
        TimestampManual ??= "";

        if (!TryBuildRequest(out var request))
        {
            return Page();
        }

        Result = await _publisher.PublishAsync(request, cancellationToken);
        _history.Add(new HistoryEntry(
            DateTimeOffset.Now,
            DescribeDestination(request),
            request.Properties.MessageType,
            request.Body.Length,
            Result.Success,
            Result.Detail));
        return Page();
    }

    private bool TryBuildRequest(out PublishRequest request)
    {
        request = null!;
        var errors = ValidationErrors;

        // Destination: empty exchange = default exchange, where the routing key names the queue.
        var exchangeName = ExchangeName.Trim();
        var routingKey = RoutingKey.Trim();
        if (exchangeName.Length == 0 && routingKey.Length == 0)
        {
            errors.Add("Destination: exchange name or routing key is required.");
        }

        // Payload
        if (string.IsNullOrWhiteSpace(Payload))
        {
            errors.Add("Payload: the message body is required.");
        }
        else
        {
            try
            {
                _ = JsonNode.Parse(Payload);
            }
            catch (JsonException ex)
            {
                var position = ex.LineNumber is { } line
                    ? $" (line {line + 1}, position {ex.BytePositionInLine})"
                    : "";
                errors.Add($"Payload: not valid JSON{position}: {ex.Message}");
            }
        }

        // Headers
        var headers = new Dictionary<string, object?>(StringComparer.Ordinal);
        var count = Math.Max(HeaderKeys.Length, Math.Max(HeaderValues.Length, HeaderTypes.Length));
        for (var i = 0; i < count; i++)
        {
            var key = (HeaderKeys.Length > i ? HeaderKeys[i] : "")?.Trim() ?? "";
            if (key.Length == 0)
            {
                continue;
            }

            var value = HeaderValues.Length > i ? HeaderValues[i] ?? "" : "";
            var type = HeaderTypes.Length > i ? HeaderTypes[i] ?? "string" : "string";
            switch (type)
            {
                case "number":
                    if (long.TryParse(value.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var l))
                    {
                        headers[key] = l;
                    }
                    else if (double.TryParse(value.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var d))
                    {
                        headers[key] = d;
                    }
                    else
                    {
                        errors.Add($"Header '{key}': '{value}' is not a number.");
                    }
                    break;
                case "boolean":
                    if (bool.TryParse(value.Trim(), out var b))
                    {
                        headers[key] = b;
                    }
                    else
                    {
                        errors.Add($"Header '{key}': '{value}' is not a boolean (true/false).");
                    }
                    break;
                default:
                    headers[key] = value;
                    break;
            }
        }

        // Properties
        byte? priority = null;
        if (Priority.Trim().Length > 0)
        {
            if (!byte.TryParse(Priority.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var p) || p > 9)
            {
                errors.Add($"Properties: priority '{Priority}' is not a number between 0 and 9.");
            }
            else
            {
                priority = p;
            }
        }

        int? expiration = null;
        if (ExpirationMs.Trim().Length > 0)
        {
            if (!int.TryParse(ExpirationMs.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var ms) || ms < 1)
            {
                errors.Add($"Properties: expiration '{ExpirationMs}' is not a positive number of milliseconds.");
            }
            else
            {
                expiration = ms;
            }
        }

        long? timestamp = null;
        if (TimestampManual.Trim().Length > 0)
        {
            if (DateTime.TryParse(
                    TimestampManual.Trim(),
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                    out var manual))
            {
                timestamp = new DateTimeOffset(manual, TimeSpan.Zero).ToUnixTimeSeconds();
            }
            else
            {
                errors.Add($"Properties: timestamp '{TimestampManual}' is not a valid date/time.");
            }
        }
        else if (TimestampNow)
        {
            timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        }

        if (errors.Count > 0)
        {
            return false;
        }

        var body = System.Text.Encoding.UTF8.GetBytes(Payload);
        request = new PublishRequest
        {
            Connection = _defaults,
            Exchange = exchangeName,
            RoutingKey = routingKey,
            Body = body,
            Headers = headers,
            Properties = new MessageProperties
            {
                ContentType = NullIfWhiteSpace(ContentType),
                ContentEncoding = NullIfWhiteSpace(ContentEncoding),
                Persistent = DeliveryMode != "transient",
                Priority = priority,
                ExpirationMs = expiration,
                MessageId = NullIfWhiteSpace(MessageId),
                CorrelationId = NullIfWhiteSpace(CorrelationId),
                // An explicitly entered type wins over the message-type dropdown.
                MessageType = NullIfWhiteSpace(MessageType) ?? NullIfWhiteSpace(MessageTypeClass),
                ReplyTo = NullIfWhiteSpace(ReplyTo),
                AppId = NullIfWhiteSpace(AppId),
                UserId = NullIfWhiteSpace(UserId),
                TimestampUnixSeconds = timestamp,
            },
        };
        return true;

        static string? NullIfWhiteSpace(string? value) =>
            string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static string DescribeDestination(PublishRequest request) =>
        $"exchange {(request.Exchange.Length == 0 ? "(default)" : request.Exchange)} / {request.RoutingKey}";
}
