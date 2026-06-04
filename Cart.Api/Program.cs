using Cart.Api.Services;
using Cart.Domain.Entities;
using Cart.Infrastructure.Cache;
using Cart.Infrastructure.Data;
using Cart.Infrastructure.ExternalServices;
using Cart.Infrastructure.Kafka;
using Cart.Infrastructure.Repositories;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;
using System;

var builder = WebApplication.CreateBuilder(args);

// Swagger
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// PostgreSQL
builder.Services.AddDbContext<CartDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Postgres"))
           .LogTo(Console.WriteLine, LogLevel.Information)
           .EnableSensitiveDataLogging());

// Redis
builder.Services.AddSingleton<IConnectionMultiplexer>(sp =>
    ConnectionMultiplexer.Connect(builder.Configuration.GetConnectionString("Redis")!));
builder.Services.AddSingleton<ICacheService<ShoppingCart>, RedisCacheService<ShoppingCart>>();
builder.Services.Configure<CacheOptions<ShoppingCart>>(builder.Configuration.GetSection("Cache:ShoppingCart"));

// Repositories
builder.Services.AddScoped<ICartRepository, CartRepository>();

// External services
builder.Services.AddSingleton<ICatalogService>(
    new CatalogGrpcClient(builder.Configuration["Services:Catalog"]!));
builder.Services.AddSingleton<IWarehouseService>(
    new WarehouseGrpcClient(builder.Configuration["Services:Warehouse"]!));

// Kafka
builder.Services.AddSingleton<IEventPublisher>(
    new KafkaEventPublisher(builder.Configuration["Kafka:BootstrapServers"]!));

// Business logic
builder.Services.AddScoped<ICartService, CartService>();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();

app.MapControllers();

app.Run();