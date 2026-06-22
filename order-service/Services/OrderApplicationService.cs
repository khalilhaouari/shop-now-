using OrderService.Data;
using OrderService.Models;
using Microsoft.EntityFrameworkCore;

namespace OrderService.Services;

public class OrderApplicationService
{
    private readonly OrderDbContext _db;
    private readonly IProductClient _productClient;
    private readonly RabbitMQPublisher _publisher;
    private readonly ILogger<OrderApplicationService> _logger;

    public class CreateOrderRequest
    {
        public string UserId { get; set; } = string.Empty;
        public List<CreateOrderItemRequest> Items { get; set; } = new();
    }

    public class CreateOrderItemRequest
    {
        public long ProductId { get; set; }
        public int Quantity { get; set; }
    }

    public OrderApplicationService(
        OrderDbContext db,
        IProductClient productClient,
        RabbitMQPublisher publisher,
        ILogger<OrderApplicationService> logger)
    {
        _db            = db;
        _productClient = productClient;
        _publisher     = publisher;
        _logger        = logger;
    }

    public async Task<List<Order>> GetAllOrdersAsync() =>
        await _db.Orders.Include(o => o.Items).ToListAsync();

    public async Task<Order?> GetOrderByIdAsync(Guid id) =>
        await _db.Orders.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == id);

    public async Task<List<Order>> GetOrdersByUserAsync(string userId) =>
        await _db.Orders.Include(o => o.Items)
                        .Where(o => o.UserId == userId)
                        .ToListAsync();

    /// <summary>
    /// Creates an order:
    /// 1. Calls product-service synchronously (Refit) to validate stock.
    /// 2. Persists the order.
    /// 3. Publishes order-created event asynchronously (RabbitMQ).
    /// </summary>
    public async Task<Order> CreateOrderAsync(CreateOrderRequest request)
    {
        decimal total = 0;
        var orderItems = new List<OrderItem>();

        foreach (var item in request.Items)
        {
            // ── Synchronous call to product-service via Refit (= Feign equivalent) ──
            bool hasStock = await _productClient.CheckStock(item.ProductId, item.Quantity);
            if (!hasStock)
                throw new InvalidOperationException(
                    $"Insufficient stock for product {item.ProductId}");

            var product = await _productClient.GetProduct(item.ProductId);
            total += product.Price * item.Quantity;
            orderItems.Add(new OrderItem
            {
                ProductId   = item.ProductId,
                ProductName = product.Name,
                Quantity    = item.Quantity,
                UnitPrice   = product.Price
            });
        }

        var order = new Order
        {
            UserId      = request.UserId,
            TotalAmount = total,
            Status      = OrderStatus.Confirmed,
            Items       = orderItems
        };

        _db.Orders.Add(order);
        await _db.SaveChangesAsync();

        // ── Asynchronous event via RabbitMQ ───────────────────────────────────
        _publisher.PublishOrderCreated(new OrderCreatedEvent(
            order.Id.ToString(),
            orderItems.Select(i => new OrderItemDto(i.ProductId, i.Quantity)).ToList()
        ));
        _logger.LogInformation("Order {OrderId} created and event published", order.Id);

        return order;
    }

    public async Task<Order> UpdateOrderStatusAsync(Guid id, OrderStatus status)
    {
        var order = await GetOrderByIdAsync(id)
            ?? throw new KeyNotFoundException($"Order {id} not found");
        order.Status = status;
        await _db.SaveChangesAsync();
        return order;
    }

    public async Task DeleteOrderAsync(Guid id)
    {
        var order = await GetOrderByIdAsync(id)
            ?? throw new KeyNotFoundException($"Order {id} not found");
        _db.Orders.Remove(order);
        await _db.SaveChangesAsync();
        _logger.LogInformation("Order {OrderId} deleted", id);
    }
}
