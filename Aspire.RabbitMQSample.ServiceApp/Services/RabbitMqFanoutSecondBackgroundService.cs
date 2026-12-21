using RabbitMQ.Client;

namespace Aspire.RabbitMQSample.ServiceApp.Services;

public class RabbitMqFanoutSecondBackgroundService(
	ILogger<RabbitMqFanoutSecondBackgroundService> logger,
	IConnection connection) : RabbitMqConsumerBackgroundService(logger, connection)
{
	protected override string ExchangeName => "amq.fanout";

	protected override string QueueName => "amqp.fanout.queue.second";

	protected override string RoutingKeyName => string.Empty;
}
