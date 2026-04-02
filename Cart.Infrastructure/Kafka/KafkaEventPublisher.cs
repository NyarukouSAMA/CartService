using Confluent.Kafka;
using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Cart.Infrastructure.Kafka;

public class KafkaEventPublisher : IEventPublisher, IDisposable
{
    private readonly IProducer<string, string> _producer;
    private const string Topic = "order.created";

    public KafkaEventPublisher(string bootstrapServers)
    {
        var config = new ProducerConfig
        {
            BootstrapServers = bootstrapServers,
            Acks = Acks.Leader
        };
        _producer = new ProducerBuilder<string, string>(config).Build();
    }

    public async Task PublishOrderCreatedAsync(
        Guid orderId,
        Guid userId,
        List<OrderItemEvent> items,
        CancellationToken ct)
    {
        var payload = JsonSerializer.Serialize(new
        {
            OrderId = orderId,
            UserId = userId,
            Items = items,
            CreatedAt = DateTime.UtcNow
        });

        await _producer.ProduceAsync(Topic, new Message<string, string>
        {
            Key = orderId.ToString(),
            Value = payload
        }, ct);
    }

    public void Dispose()
    {
        _producer?.Dispose();
    }
}