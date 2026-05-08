using PAge_API.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHttpClient();

// Kafka Producer - Singleton (IProducer là thread-safe)
builder.Services.AddSingleton<IKafkaProducerService, KafkaProducerService>();

// Event Normalizer
builder.Services.AddScoped<IEventNormalizerService, EventNormalizerService>();

// Webhook Service
builder.Services.AddScoped<IWebhookService, WebhookService>();

// AI Analyzer
builder.Services.AddHttpClient<IAiAnalyzerService, AiAnalyzerService>();

// Facebook Action
builder.Services.AddHttpClient<IFacebookActionService, FacebookActionService>();

// Spam Detector - Singleton để giữ state blacklist/history
builder.Services.AddSingleton<ISpamDetectorService, SpamDetectorService>();

// Core Processing - BackgroundService consume Kafka
builder.Services.AddHostedService<CoreProcessingService>();
Console.OutputEncoding = System.Text.Encoding.UTF8;

// Webhook service chạy trên port 3001
//builder.WebHost.UseUrls("http://0.0.0.0:3001");

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();