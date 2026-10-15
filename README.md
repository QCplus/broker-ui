# broker-ui

A small ASP.NET Core Razor Pages web site for publishing messages to a RabbitMQ broker.
Useful as a testing tool: compose a JSON payload, add headers and basic properties,
and send it to a queue or an exchange.

## Run

```bash
dotnet run --project D:\projects\broker-ui
```

Then open http://localhost:5080.

## Configuration

Broker connection settings (host, port, user name, password, virtual host)
are read from the `RabbitMq` section of `appsettings.json` and are not shown
in the UI.

## Features

- **Destination** (collapsible, hidden by default): exchange name + routing
  key; an empty exchange name publishes to the default exchange (the routing
  key then names the queue).
- **Payload**: a message-type dropdown listing concrete classes inheriting
  `BrokerMessage` (`External/`, discovered by reflection) — selecting one fills
  the textarea with a JSON skeleton of its properties (property names as
  declared, PascalCase) and sets the AMQP `type`
  property to the class name (an explicit `type` in Properties takes
  precedence) — plus a JSON textarea with validation (invalid JSON is not
  sent), a Format button and a sample.
- **Headers**: dynamic key/value rows with a string / number / boolean type
  selector — numbers and booleans are sent as native AMQP header types.
- **Properties** (collapsible, hidden by default): content_type,
  content_encoding, delivery_mode (persistent / transient), priority,
  expiration (TTL ms), message_id, correlation_id, type, reply_to, app_id,
  user_id and timestamp ("now" or a manual date/time). UUID generator buttons
  for message_id / correlation_id.
- **Result & history**: each publish reports success (with publisher
  confirmation) or the broker's error; the last 20 publishes are listed.

Note: RabbitMQ.Client 7.x adds an internal `x-dotnet-pub-seq-no` header to
messages published with publisher-confirmation tracking enabled; it is safe
to ignore or filter out.

## Project layout

- `Pages/Index.cshtml(.cs)` — the publish form (Razor Pages)
- `Services/RabbitMqPublisher.cs` — connection + publish logic (RabbitMQ.Client 7.x)
- `Services/MessageHistory.cs` — in-memory history of recent publishes
- `Models/PublishModels.cs` — request/result models and `RabbitMq` config section
