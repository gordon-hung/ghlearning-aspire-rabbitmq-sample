
var builder = DistributedApplication.CreateBuilder(args);

var username = builder.AddParameter("username", secret: true);
var password = builder.AddParameter("password", secret: true);
var token = builder.AddParameter("token", secret: true);

var rabbitMQConnection = builder.AddRabbitMQ("RabbitMQConnection", username, password).WithManagementPlugin(port: 15672);

builder.AddDotnetProject("aspire-rabbitmqsample-clientapp", "../Aspire.RabbitMQSample.ClientApp/Aspire.RabbitMQSample.ClientApp.csproj")
	.WithReference(rabbitMQConnection)
	.WaitFor(rabbitMQConnection)
	.WithEnvironment("RABBITMQ_USERNAME", username)
	.WithEnvironment("RABBITMQ_PASSWORD", password)
	.WithEnvironment("RABBITMQ_TOKEN", token);

builder.AddDotnetProject("aspire-rabbitmqsample-serviceapp", "../Aspire.RabbitMQSample.ServiceApp/Aspire.RabbitMQSample.ServiceApp.csproj")
	.WithReference(rabbitMQConnection)
	.WaitFor(rabbitMQConnection)
	.WithEnvironment("RABBITMQ_USERNAME", username)
	.WithEnvironment("RABBITMQ_PASSWORD", password)
	.WithEnvironment("RABBITMQ_TOKEN", token);

builder.Build().Run();
