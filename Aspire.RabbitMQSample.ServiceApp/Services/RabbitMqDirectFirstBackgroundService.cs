using RabbitMQ.Client;

namespace Aspire.RabbitMQSample.ServiceApp.Services;

public class RabbitMqDirectFirstBackgroundService(
	ILogger<RabbitMqDirectFirstBackgroundService> logger,
	IConnection connection) : RabbitMqConsumerBackgroundService(logger, connection)
{
	protected override string ExchangeName => "amq.direct";

	protected override string QueueName => "amqp.direct.queue";

	protected override string RoutingKeyName => "amqp.direct.routingKey.first";
}
