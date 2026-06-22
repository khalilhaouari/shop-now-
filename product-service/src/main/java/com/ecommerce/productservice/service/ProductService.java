package com.ecommerce.productservice.service;

import com.ecommerce.productservice.config.RabbitMQConfig;
import com.ecommerce.productservice.dto.OrderCreatedEvent;
import com.ecommerce.productservice.model.Product;
import com.ecommerce.productservice.repository.ProductRepository;
import lombok.RequiredArgsConstructor;
import lombok.extern.slf4j.Slf4j;
import org.springframework.amqp.rabbit.annotation.RabbitListener;
import org.springframework.amqp.rabbit.core.RabbitTemplate;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;

import java.util.List;
import java.util.Map;

@Service
@RequiredArgsConstructor
@Slf4j
public class ProductService {

    private final ProductRepository productRepository;
    private final RabbitTemplate rabbitTemplate;

    public List<Product> getAllProducts() {
        return productRepository.findAll();
    }

    public Product getProductById(Long id) {
        return productRepository.findById(id)
                .orElseThrow(() -> new RuntimeException("Product not found with id: " + id));
    }

    public Product createProduct(Product product) {
        return productRepository.save(product);
    }

    public Product updateProduct(Long id, Product updated) {
        Product existing = getProductById(id);
        existing.setName(updated.getName());
        existing.setDescription(updated.getDescription());
        existing.setPrice(updated.getPrice());
        existing.setStock(updated.getStock());
        existing.setCategory(updated.getCategory());
        return productRepository.save(existing);
    }

    public void deleteProduct(Long id) {
        productRepository.deleteById(id);
    }

    public List<Product> getByCategory(String category) {
        return productRepository.findByCategory(category);
    }

    public List<Product> searchByName(String name) {
        return productRepository.findByNameContainingIgnoreCase(name);
    }

    /**
     * Checks if stock is sufficient for a given product (called via Feign from order-service).
     */
    public boolean checkStock(Long productId, int quantity) {
        Product product = getProductById(productId);
        return product.getStock() >= quantity;
    }

    /**
     * Async listener: consumes order.created events from RabbitMQ and decrements stock.
     */
    @RabbitListener(queues = RabbitMQConfig.ORDER_QUEUE)
    @Transactional
    public void handleOrderCreated(OrderCreatedEvent event) {
        log.info("Received order-created event for orderId: {}", event.getOrderId());
        for (OrderCreatedEvent.OrderItemDto item : event.getItems()) {
            Product product = getProductById(item.getProductId());
            int newStock = product.getStock() - item.getQuantity();
            product.setStock(newStock);
            productRepository.save(product);
            log.info("Updated stock for product {}: new stock = {}", product.getId(), newStock);

            // If stock falls below threshold, publish a stock alert event
            if (newStock < 5) {
                Map<String, Object> alert = Map.of(
                        "productId", product.getId(),
                        "productName", product.getName(),
                        "remainingStock", newStock
                );
                rabbitTemplate.convertAndSend(
                        RabbitMQConfig.STOCK_ALERT_EXCHANGE,
                        RabbitMQConfig.STOCK_ALERT_ROUTING_KEY,
                        alert
                );
                log.warn("Stock alert sent for product {}: only {} left", product.getName(), newStock);
            }
        }
    }
}
