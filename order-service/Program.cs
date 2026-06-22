using Microsoft.EntityFrameworkCore;
using OrderService.Data;
using OrderService.Services;
using Refit;
using Steeltoe.Discovery.Client;

var builder = WebApplication.CreateBuilder(args);

// ── Database ──────────────────────────────────────────────────────────────────
builder.Services.AddDbContext<OrderDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// ── Eureka Service Discovery ──────────────────────────────────────────────────
builder.Services.AddDiscoveryClient(builder.Configuration);

// ── Refit HTTP client for product-service (synchronous communication) ─────────
builder.Services.AddRefitClient<IProductClient>()
    .ConfigureHttpClient(c =>
        c.BaseAddress = new Uri(builder.Configuration["ProductServiceUrl"]
                                ?? "http://product-service:8081"));

// ── RabbitMQ ──────────────────────────────────────────────────────────────────
builder.Services.AddSingleton<RabbitMQPublisher>();
builder.Services.AddHostedService<StockAlertConsumer>();

// ── Application services ──────────────────────────────────────────────────────
builder.Services.AddScoped<OrderApplicationService>();

// ── Auth (Keycloak JWT) ───────────────────────────────────────────────────────
builder.Services.AddAuthentication("Bearer")
    .AddJwtBearer("Bearer", options =>
    {
        options.Authority = builder.Configuration["Keycloak:Authority"];
        options.RequireHttpsMetadata = false;
        options.Audience = "account";
    });

builder.Services.AddAuthorization();

// ── Swagger ───────────────────────────────────────────────────────────────────
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddControllers();

var app = builder.Build();

// ── Apply DB migrations automatically ────────────────────────────────────────
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
    db.Database.Migrate();
}

app.UseSwagger();
app.UseSwaggerUI();

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();
