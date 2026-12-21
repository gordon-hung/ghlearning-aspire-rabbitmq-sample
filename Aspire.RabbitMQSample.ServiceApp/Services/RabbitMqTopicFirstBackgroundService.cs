using RabbitMQ.Client;

namespace Aspire.RabbitMQSample.ServiceApp.Services;

public class RabbitMqTopicFirstBackgroundService(
	ILogger<RabbitMqTopicFirstBackgroundService> logger,
	IConnection connection) : RabbitMqConsumerBackgroundService(logger, connection)
{
	protected override string ExchangeName => "amq.topic";

	protected override string QueueName => "amqp.topic.queue.first";

	protected override string RoutingKeyName => "amqp.topic.routingkey.*";
}
