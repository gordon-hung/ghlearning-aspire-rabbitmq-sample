# ghlearning-aspire-rabbitmq-sample

[![.NET](https://github.com/gordon-hung/ghlearning-aspire-rabbitmq-sample/actions/workflows/dotnet.yml/badge.svg)](https://github.com/gordon-hung/ghlearning-aspire-rabbitmq-sample/actions/workflows/dotnet.yml) [![Ask DeepWiki](https://deepwiki.com/badge.svg)](https://deepwiki.com/gordon-hung/ghlearning-aspire-rabbitmq-sample) [![codecov](https://codecov.io/gh/gordon-hung/ghlearning-aspire-rabbitmq-sample/graph/badge.svg)](https://codecov.io/gh/gordon-hung/ghlearning-aspire-rabbitmq-sample)

**English** | [繁體中文](README.zh-TW.md)

A .NET Aspire sample that shows the four **RabbitMQ** exchange types with the Aspire RabbitMQ client integration (`Aspire.RabbitMQ.Client`). The integration registers an `IConnection` and wires up health checks, logging and telemetry. The Aspire app host starts RabbitMQ (with the management plugin on port 15672) and two services: a client that publishes and a service that consumes.

## Tech stack

- .NET 11 / ASP.NET Core Web API
- Aspire 17 (`Aspire.Hosting.RabbitMQ`, `Aspire.RabbitMQ.Client`)
- RabbitMQ.Client 7 (fully asynchronous `IChannel` API)
- xUnit and NSubstitute

## Exchange types

| Client endpoint | Exchange | Routing key / headers | Queues in `ServiceApp` |
|---|---|---|---|
| `POST /direct/first`, `/direct/second` | `amq.direct` | `amqp.direct.routingKey.first` / `.second` | `amqp.direct.queue` (bound to both keys, shared by two consumers) |
| `POST /fanout` | `amq.fanout` | — | `amqp.fanout.queue.first`, `amqp.fanout.queue.second` (each gets a copy) |
| `POST /topic/first`, `/topic/second`, `/topic/other` | `amq.topic` | `amqp.topic.routingkey.first` / `.second`, `amqp.topic.other.other` | `amqp.topic.queue.first` and `.second` (`amqp.topic.routingkey.*`), `amqp.topic.queue.other` (`amqp.topic.other.*`) |
| `POST /headers/all`, `/headers/any` | `amq.headers` | `x-match`, `token`, `event` | `amqp.headers.queue.all` (`x-match: all`), `amqp.headers.queue.any` (`x-match: any`) |

The body of each request is a JSON string. Every consumer logs the message as JSON; the headers consumers also log the message headers. The `token` header comes from the `RABBITMQ_TOKEN` setting, which the app host passes from its `token` parameter.

## Project structure

| Project | Responsibility |
|---|---|
| `Aspire.RabbitMQSample.AppHost` | Aspire app host. Adds the `RabbitMQConnection` broker and both services with `AddDotnetProject`. The `username`, `password` and `token` parameters come from `appsettings.json` (local development values). |
| `Aspire.RabbitMQSample.ServiceDefaults` | Shared Aspire defaults: OpenTelemetry, health checks, service discovery and resilience. |
| `Aspire.RabbitMQSample.ClientApp` | Web API that publishes through `RabbitMqPublisher` on a short-lived channel. |
| `Aspire.RabbitMQSample.ServiceApp` | Consumer background services; each derives from `RabbitMqConsumerBackgroundService` and only declares its exchange, queue, routing key and binding arguments. Queues are declared durable: RabbitMQ 4.x rejects transient non-exclusive queues. |
| `Aspire.RabbitMQSample.ClientApp.UnitTest` / `ServiceApp.UnitTest` | Unit tests with substituted `IConnection` and `IChannel`. No RabbitMQ server is needed. |

## Getting started

Prerequisites: [.NET 11 SDK](https://dotnet.microsoft.com/download) and a container runtime such as Docker Desktop.

```bash
dotnet restore
dotnet build
dotnet test
dotnet run --project Aspire.RabbitMQSample.AppHost
```

Then call the client with `Aspire.RabbitMQSample.ClientApp/Aspire.RabbitMQSample.ClientApp.http` or `/swagger`, and watch the `ServiceApp` logs in the Aspire dashboard or the queues in the RabbitMQ management UI (http://localhost:15672).

## For AI agents

See [AGENTS.md](AGENTS.md) for repository conventions and commands.
