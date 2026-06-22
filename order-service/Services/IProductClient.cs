using Refit;

namespace OrderService.Services;

/// <summary>
/// Refit interface for synchronous communication with product-service.
/// Equivalent to Feign Client in Spring Boot.
/// </summary>
public interface IProductClient
{
    /// <summary>
    /// Check if a product has enough stock (synchronous call via HTTP).
    /// </summary>
    [Get("/api/products/internal/check-stock/{productId}?quantity={quantity}")]
    Task<bool> CheckStock(long productId, int quantity);

    /// <summary>
    /// Get product details by ID (synchronous call).
    /// </summary>
    [Get("/api/products/public/{productId}")]
    Task<ProductDto> GetProduct(long productId);
}

public record ProductDto(
    long Id,
    string Name,
    string Description,
    decimal Price,
    int Stock,
    string Category
);
