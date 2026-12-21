using System.Text.Json;

using RabbitMQ.Client;

namespace Aspire.RabbitMQSample.ClientApp;

internal static class RabbitMqPublisher
{
	/// <summary>
	/// Publishes <paramref name="message"/> as a JSON body ({ LogAt, Message }) on a short-lived channel.
	/// </summary>
	public static async ValueTask PublishAsync(
		this IConnection connection,
		string exchange,
		string routingKey,
		string message,
		IDictionary<string, object?>? headers = null,
		CancellationToken cancellationToken = default)
	{
		var body = JsonSerializer.SerializeToUtf8Bytes(new
		{
			LogAt = DateTime.UtcNow.ToString("u"),
			Message = message
		});

		var channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken).ConfigureAwait(false);
		await using (channel.ConfigureAwait(false))
		{
			var properties = new BasicProperties { Headers = headers };
			await channel.BasicPublishAsync(
				exchange: exchange,
				routingKey: routingKey,
				mandatory: false,
				basicProperties: properties,
				body: body,
				cancellationToken: cancellationToken).ConfigureAwait(false);
		}
	}
}
