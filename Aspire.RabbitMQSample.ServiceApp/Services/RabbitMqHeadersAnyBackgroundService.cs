using RabbitMQ.Client;

namespace Aspire.RabbitMQSample.ServiceApp.Services;

public class RabbitMqHeadersAnyBackgroundService(
	ILogger<RabbitMqHeadersAnyBackgroundService> logger,
	IConfiguration configuration,
	IConnection connection) : RabbitMqConsumerBackgroundService(logger, connection)
{
	protected override string ExchangeName => "amq.headers";

	protected override string QueueName => "amqp.headers.queue.any";

	protected override string RoutingKeyName => string.Empty;

	protected override bool LogHeaders => true;

	protected override IDictionary<string, object?> BindingArguments => new Dictionary<string, object?>
	{
		{ "x-match", "any" }, // x-match: "all" or "any"
		{ "token", configuration.GetValue("RABBITMQ_TOKEN", "qwerASDFzxcv") },
		{ "event", "any" }
	};
}
