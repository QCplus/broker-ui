using BrokerUi.Models;
using RabbitMQ.Client;
using RabbitMQ.Client.Exceptions;

namespace BrokerUi.Services;

public interface IRabbitMqPublisher
{
    Task<PublishResult> PublishAsync(PublishRequest request, CancellationToken cancellationToken = default);
}

/// <summary>
/// Publishes a single message. A fresh connection/channel per publish keeps the tool
/// stateless: connection settings can change between requests and nothing needs recovery logic.
/// </summary>
public sealed class RabbitMqPublisher : IRabbitMqPublisher
{
    public async Task<PublishResult> PublishAsync(PublishRequest request, CancellationToken cancellationToken = default)
    {
        var connection = request.Connection;
        var factory = new ConnectionFactory
        {
            HostName = connection.Host,
            Port = connection.Port,
            UserName = connection.UserName,
            Password = connection.Password,
            VirtualHost = string.IsNullOrWhiteSpace(connection.VirtualHost) ? "/" : connection.VirtualHost,
            ClientProvidedName = "broker-ui",
        };

        try
        {
            await using var amqpConnection = await factory.CreateConnectionAsync(cancellationToken);
            var channelOptions = new CreateChannelOptions(
                publisherConfirmationsEnabled: true,
                publisherConfirmationTrackingEnabled: true);
            await using var channel = await amqpConnection.CreateChannelAsync(channelOptions, cancellationToken);

            await channel.BasicPublishAsync(
                exchange: request.Exchange,
                routingKey: request.RoutingKey,
                mandatory: false,
                basicProperties: MapProperties(request),
                body: request.Body,
                cancellationToken: cancellationToken);

            return PublishResult.Ok(
                $"Published {request.Body.Length} bytes to {Describe(request)} — publisher confirmation received.");
        }
        catch (PublishException ex)
        {
            return PublishResult.Fail($"Broker negatively acknowledged the message: {ex.Message}");
        }
        catch (OperationInterruptedException ex)
        {
            var reason = ex.ShutdownReason?.ReplyText ?? ex.Message;
            return PublishResult.Fail($"Broker rejected the operation: {reason}");
        }
        catch (BrokerUnreachableException ex)
        {
            return PublishResult.Fail(
                $"Could not reach the broker at {connection.Host}:{connection.Port} (vhost '{factory.VirtualHost}'): {ex.Message}");
        }
    }

    private static BasicProperties MapProperties(PublishRequest request)
    {
        var p = request.Properties;
        var props = new BasicProperties
        {
            DeliveryMode = p.Persistent ? DeliveryModes.Persistent : DeliveryModes.Transient,
        };

        if (!string.IsNullOrWhiteSpace(p.ContentType)) props.ContentType = p.ContentType;
        if (!string.IsNullOrWhiteSpace(p.ContentEncoding)) props.ContentEncoding = p.ContentEncoding;
        if (p.Priority is { } priority) props.Priority = priority;
        if (p.ExpirationMs is { } expiration) props.Expiration = expiration.ToString();
        if (!string.IsNullOrWhiteSpace(p.MessageId)) props.MessageId = p.MessageId;
        if (!string.IsNullOrWhiteSpace(p.CorrelationId)) props.CorrelationId = p.CorrelationId;
        if (!string.IsNullOrWhiteSpace(p.MessageType)) props.Type = p.MessageType;
        if (!string.IsNullOrWhiteSpace(p.ReplyTo)) props.ReplyTo = p.ReplyTo;
        if (!string.IsNullOrWhiteSpace(p.AppId)) props.AppId = p.AppId;
        if (!string.IsNullOrWhiteSpace(p.UserId)) props.UserId = p.UserId;
        if (p.TimestampUnixSeconds is { } unixSeconds) props.Timestamp = new AmqpTimestamp(unixSeconds);
        if (request.Headers.Count > 0) props.Headers = new Dictionary<string, object?>(request.Headers);

        return props;
    }

    private static string Describe(PublishRequest request) =>
        request.Exchange.Length == 0
            ? $"the default exchange with routing key '{request.RoutingKey}'"
            : $"exchange '{request.Exchange}' with routing key '{request.RoutingKey}'";
}
