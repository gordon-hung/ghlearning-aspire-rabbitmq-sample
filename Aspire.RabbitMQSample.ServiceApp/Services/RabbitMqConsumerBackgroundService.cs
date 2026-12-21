using System.Text.Json;

using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Aspire.RabbitMQSample.ServiceApp.Services;

/// <summary>
/// Declares a queue, binds it to an exchange and logs every message it receives.
/// </summary>
public abstract class RabbitMqConsumerBackgroundService(
	ILogger logger,
	IConnection connection) : BackgroundService
{
	protected abstract string ExchangeName { get; }

	protected abstract string QueueName { get; }

	protected abstract string RoutingKeyName { get; }

	/// <summary>
	/// Binding arguments, used by the headers exchange.
	/// </summary>
	protected virtual IDictionary<string, object?>? BindingArguments => null;

	/// <summary>
	/// Whether the message headers are written to the log.
	/// </summary>
	protected virtual bool LogHeaders => false;

	protected override async Task ExecuteAsync(CancellationToken stoppingToken)
	{
		var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken).ConfigureAwait(false);
		try
		{
			// RabbitMQ 4.x rejects transient (non-durable) non-exclusive queues, and the direct queue is shared
			// by two consumers so it cannot be exclusive: declare the queues as durable.
			_ = await channel.QueueDeclareAsync(
				queue: QueueName,
				durable: true,
				exclusive: false,
				autoDelete: false,
				cancellationToken: stoppingToken).ConfigureAwait(false);
			await channel.QueueBindAsync(
				queue: QueueName,
				exchange: ExchangeName,
				routingKey: RoutingKeyName,
				arguments: BindingArguments,
				cancellationToken: stoppingToken).ConfigureAwait(false);

			var consumer = new AsyncEventingBasicConsumer(channel);
			consumer.ReceivedAsync += (_, ea) =>
			{
				LogMessage(ea);
				return Task.CompletedTask;
			};

			_ = await channel.BasicConsumeAsync(
				queue: QueueName,
				autoAck: true,
				consumer: consumer,
				cancellationToken: stoppingToken).ConfigureAwait(false);

			// Keep consuming until the host stops.
			await Task.Delay(Timeout.Infinite, stoppingToken).ConfigureAwait(false);
		}
		catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
		{
		}
		finally
		{
			await channel.CloseAsync().ConfigureAwait(false);
			await channel.DisposeAsync().ConfigureAwait(false);
		}
	}

	private void LogMessage(BasicDeliverEventArgs ea)
	{
		var message = JsonSerializer.Deserialize<object>(ea.Body.Span);
		var data = LogHeaders
			? (object)new
			{
				LogAt = DateTimeOffset.UtcNow.ToString("O"),
				ea.Exchange,
				ea.RoutingKey,
				ea.BasicProperties.Headers,
				Message = message
			}
			: new
			{
				LogAt = DateTimeOffset.UtcNow.ToString("O"),
				ea.Exchange,
				ea.RoutingKey,
				Message = message
			};
		logger.LogInformation("{logInformation}", JsonSerializer.Serialize(data));
	}
}
