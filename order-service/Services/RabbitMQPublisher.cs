using System.Text;
using System.Text.Json;
using RabbitMQ.Client;

namespace OrderService.Services;

/// <summary>
/// Publishes events to RabbitMQ (asynchronous communication).
/// </summary>
public class RabbitMQPublisher : IDisposable
{
    private readonly IConnection _connection;
    private readonly IModel _channel;
    private const string OrderExchange = "order.exchange";

    public RabbitMQPublisher(IConfiguration configuration)
    {
        var factory = new ConnectionFactory
        {
            HostName = configuration["RabbitMQ:Host"] ?? "rabbitmq",
            Port     = int.Parse(configuration["RabbitMQ:Port"] ?? "5672"),
            UserName = configuration["RabbitMQ:Username"] ?? "guest",
            Password = configuration["RabbitMQ:Password"] ?? "guest"
        };

        _connection = factory.CreateConnection();
        _channel    = _connection.CreateModel();

        _channel.ExchangeDeclare(exchange: OrderExchange, type: ExchangeType.Topic, durable: true);
    }

    /// <summary>
    /// Publishes an order-created event so product-service can update stock.
    /// </summary>
    public void PublishOrderCreated(OrderCreatedEvent orderEvent)
    {
        var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(orderEvent));
        var props = _channel.CreateBasicProperties();
        props.Persistent = true;
        props.ContentType = "application/json";

        _channel.BasicPublish(
            exchange: OrderExchange,
            routingKey: "order.created",
            basicProperties: props,
            body: body
        );
    }

    public void Dispose()
    {
        _channel?.Close();
        _connection?.Close();
    }
}

public record OrderCreatedEvent(string OrderId, List<OrderItemDto> Items);
public record OrderItemDto(long ProductId, int Quantity);
