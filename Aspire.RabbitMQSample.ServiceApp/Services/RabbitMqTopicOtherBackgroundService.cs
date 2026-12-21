using RabbitMQ.Client;

namespace Aspire.RabbitMQSample.ServiceApp.Services;

public class RabbitMqTopicOtherBackgroundService(
	ILogger<RabbitMqTopicOtherBackgroundService> logger,
	IConnection connection) : RabbitMqConsumerBackgroundService(logger, connection)
{
	protected override string ExchangeName => "amq.topic";

	protected override string QueueName => "amqp.topic.queue.other";

	protected override string RoutingKeyName => "amqp.topic.other.*";
}
