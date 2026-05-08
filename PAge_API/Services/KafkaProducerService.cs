using Confluent.Kafka;
using System.Text.Json;

namespace PAge_API.Services
{
    public class KafkaProducerService : IKafkaProducerService, IDisposable
    {
        private readonly IProducer<string, string> _producer;
        private readonly ILogger<KafkaProducerService> _logger;

        public KafkaProducerService(IConfiguration config, ILogger<KafkaProducerService> logger)
        {
            _logger = logger;
            var bootstrapServers = config["Kafka:BootstrapServers"] ?? "localhost:9092";
            var producerConfig = new ProducerConfig
            {
                BootstrapServers = bootstrapServers,
                Acks = Acks.All,
                MessageSendMaxRetries = 3,
                RetryBackoffMs = 500,
                EnableIdempotence = false
            };
            _producer = new ProducerBuilder<string, string>(producerConfig).Build();
            _logger.LogInformation("KafkaProducerService khởi tạo. BootstrapServers: {Servers}", bootstrapServers);
        }

        public async Task PublishAsync<T>(string topic, string key, T message)
        {
            var json = JsonSerializer.Serialize(message, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                WriteIndented = false
            });
            await PublishRawAsync(topic, key, json);
        }

        public async Task PublishRawAsync(string topic, string key, string jsonMessage)
        {
            try
            {
                var kafkaMessage = new Message<string, string>
                {
                    Key = key,
                    Value = jsonMessage,
                    Headers = new Headers
                    {
                        { "source", System.Text.Encoding.UTF8.GetBytes("facebook-webhook") },
                        { "published_at", System.Text.Encoding.UTF8.GetBytes(DateTime.UtcNow.ToString("o")) }
                    }
                };
                var result = await _producer.ProduceAsync(topic, kafkaMessage);
                _logger.LogInformation(
                    "✅ Published to Kafka | Topic: {Topic} | Key: {Key} | Partition: {Partition} | Offset: {Offset}",
                    topic, key, result.Partition.Value, result.Offset.Value);
            }
            catch (ProduceException<string, string> ex)
            {
                _logger.LogError(ex, "❌ Kafka ProduceException | Topic: {Topic} | Error: {Error}", topic, ex.Error.Reason);
                throw;
            }
        }

        public void Dispose()
        {
            _producer.Flush(TimeSpan.FromSeconds(10));
            _producer.Dispose();
        }
    }
}