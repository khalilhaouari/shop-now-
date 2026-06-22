# 🛒 ShopNow — E-Commerce Microservices Architecture

> Projet de validation — Applications Web Distribuées (SR)

## Architecture

```
┌─────────────────────────────────────────────────────────────┐
│                        Frontend (Angular)                    │
│                        http://localhost:4200                 │
└────────────────────────────┬────────────────────────────────┘
                             │ HTTP
┌────────────────────────────▼────────────────────────────────┐
│              API Gateway (Spring Cloud Gateway)              │
│              http://localhost:8080                           │
│              🔐 Keycloak JWT validation + Role-based access  │
└──────────┬─────────────────────────┬───────────────────────┘
           │                         │
┌──────────▼──────────┐   ┌──────────▼──────────────────────┐
│  product-service    │   │  order-service                   │
│  Spring Boot + MySQL│   │  .NET 8 + PostgreSQL             │
│  :8081              │   │  :5000                           │
└──────────┬──────────┘   └──────────┬───────────────────────┘
           │                         │
           └────────┬────────────────┘
                    │ RabbitMQ (async)
                    ▼
           ┌─────────────────┐
           │    RabbitMQ     │
           │    :5672        │
           │    UI: :15672   │
           └─────────────────┘

Supporting services:
  - Eureka Server      :8761
  - Config Server      :8888
  - Keycloak           :8180
```

## Communication Between Microservices

### Synchronous (Feign / Refit HTTP)
| # | From | To | Description |
|---|------|----|-------------|
| 1 | order-service | product-service | Check stock before creating order |
| 2 | order-service | product-service | Fetch product details (name, price) |

### Asynchronous (RabbitMQ)
| # | Publisher | Consumer | Event | Description |
|---|-----------|----------|-------|-------------|
| 1 | order-service | product-service | `order.created` | Decrement stock after order |
| 2 | product-service | order-service | `stock.alert` | Notify when stock < 5 |

## Security (Keycloak)

- Realm: `ecommerce`
- Roles: `USER`, `ADMIN`
- Default users:
  | User | Password | Role |
  |------|----------|------|
  | user1 | user123 | USER |
  | admin1 | admin123 | ADMIN |

- Gateway validates JWT tokens from Keycloak
- Role-based access:
  - `GET /api/products/public/**` → public
  - `POST/PUT/DELETE /api/products/**` → ADMIN only
  - `/api/orders/**` → USER or ADMIN

## Prerequisites

- Docker Desktop
- Java 17+ & Maven (for building Spring Boot jars)
- .NET 8 SDK (for building order-service)
- Node.js 20+ (for building frontend)

## Build & Run

### Step 1: Build all Spring Boot services

```bash
cd config-server  && mvn clean package -DskipTests && cd ..
cd eureka-server  && mvn clean package -DskipTests && cd ..
cd api-gateway    && mvn clean package -DskipTests && cd ..
cd product-service && mvn clean package -DskipTests && cd ..
```

### Step 2: Launch everything with Docker Compose

```bash
docker-compose up --build
```

### Step 3: Access the services

| Service | URL |
|---------|-----|
| Frontend | http://localhost:4200 |
| API Gateway | http://localhost:8080 |
| Eureka Dashboard | http://localhost:8761 |
| Config Server | http://localhost:8888 |
| Keycloak Admin | http://localhost:8180 (admin/admin) |
| RabbitMQ UI | http://localhost:15672 (guest/guest) |
| Product Swagger | http://localhost:8081/swagger-ui.html |
| Order Swagger | http://localhost:5000/swagger |

## API Examples

### Get all products (public)
```http
GET http://localhost:8080/api/products/public
```

### Create a product (requires ADMIN token)
```http
POST http://localhost:8080/api/products
Authorization: Bearer <token>
Content-Type: application/json

{
  "name": "Laptop Pro",
  "description": "High-performance laptop",
  "price": 1299.99,
  "stock": 50,
  "category": "Electronics"
}
```

### Create an order (requires USER token)
```http
POST http://localhost:8080/api/orders
Authorization: Bearer <token>
Content-Type: application/json

{
  "userId": "user1",
  "items": [
    { "productId": 1, "quantity": 2 }
  ]
}
```

## Project Structure

```
ecommerce-microservices/
├── config-server/          Spring Boot — Centralized configuration
├── eureka-server/          Spring Boot — Service discovery
├── api-gateway/            Spring Boot — Gateway + Keycloak security
├── product-service/        Spring Boot — Products + MySQL
├── order-service/          .NET 8 — Orders + PostgreSQL
├── frontend/               Angular 17 — UI
├── keycloak/               Keycloak realm configuration
└── docker-compose.yml      Full stack orchestration
```

## Added Value (Valeurs ajoutées)

- ✅ Swagger/OpenAPI on product-service and order-service
- ✅ RabbitMQ Management UI for monitoring queues
- ✅ Keycloak with customized realm and pre-configured users/roles
- ✅ Health checks on all Docker services
- ✅ Auto DB migration (.NET EF Core)
2026-06-22 20:29
