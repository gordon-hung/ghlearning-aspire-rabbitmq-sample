using RabbitMQ.Client;

namespace Aspire.RabbitMQSample.ServiceApp.Services;

public class RabbitMqFanoutFirstBackgroundService(
	ILogger<RabbitMqFanoutFirstBackgroundService> logger,
	IConnection connection) : RabbitMqConsumerBackgroundService(logger, connection)
{
	protected override string ExchangeName => "amq.fanout";

	protected override string QueueName => "amqp.fanout.queue.first";

	protected override string RoutingKeyName => string.Empty;
}
