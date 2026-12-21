using RabbitMQ.Client;

namespace Aspire.RabbitMQSample.ServiceApp.Services;

public class RabbitMqTopicSecondBackgroundService(
	ILogger<RabbitMqTopicSecondBackgroundService> logger,
	IConnection connection) : RabbitMqConsumerBackgroundService(logger, connection)
{
	protected override string ExchangeName => "amq.topic";

	protected override string QueueName => "amqp.topic.queue.second";

	protected override string RoutingKeyName => "amqp.topic.routingkey.*";
}
