namespace PAge_API.Services
{
    /// Interface publish message vào Kafka topic
    public interface IKafkaProducerService
    {
        /// Publish một object bất kỳ (sẽ serialize thành JSON) vào topic chỉ định
        Task PublishAsync<T>(string topic, string key, T message);
        /// Publish raw JSON string vào topic chỉ định
        Task PublishRawAsync(string topic, string key, string jsonMessage);
    }
}