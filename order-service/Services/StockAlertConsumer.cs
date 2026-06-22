using System.Text;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace OrderService.Services;

/// <summary>
/// Consumes stock alert events from product-service via RabbitMQ.
/// Demonstrates asynchronous communication scenario 2:
/// order-service listens for low-stock alerts to potentially cancel pending orders.
/// </summary>
public class StockAlertConsumer : BackgroundService
{
    private readonly ILogger<StockAlertConsumer> _logger;
    private readonly IConfiguration _configuration;
    private IConnection? _connection;
    private IModel? _channel;
    private const string StockAlertQueue = "stock.alert.queue";
    private const string StockExchange   = "stock.exchange";

    public StockAlertConsumer(ILogger<StockAlertConsumer> logger, IConfiguration configuration)
    {
        _logger = logger;
        _configuration = configuration;
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            var factory = new ConnectionFactory
            {
                HostName = _configuration["RabbitMQ:Host"] ?? "rabbitmq",
                Port     = int.Parse(_configuration["RabbitMQ:Port"] ?? "5672"),
                UserName = _configuration["RabbitMQ:Username"] ?? "guest",
                Password = _configuration["RabbitMQ:Password"] ?? "guest"
            };

            _connection = factory.CreateConnection();
            _channel    = _connection.CreateModel();

            _channel.ExchangeDeclare(StockExchange, ExchangeType.Topic, durable: true);
            _channel.QueueDeclare(StockAlertQueue, durable: true, exclusive: false, autoDelete: false);
            _channel.QueueBind(StockAlertQueue, StockExchange, "stock.alert");

            var consumer = new EventingBasicConsumer(_channel);
            consumer.Received += (_, ea) =>
            {
                var message = Encoding.UTF8.GetString(ea.Body.ToArray());
                _logger.LogWarning("⚠️  Stock alert received by order-service: {Message}", message);
                // Business logic: notify customers, flag orders, etc.
                _channel.BasicAck(ea.DeliveryTag, false);
            };

            _channel.BasicConsume(queue: StockAlertQueue, autoAck: false, consumer: consumer);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to start StockAlertConsumer");
        }

        return Task.CompletedTask;
    }

    public override void Dispose()
    {
        _channel?.Close();
        _connection?.Close();
        base.Dispose();
    }
}
