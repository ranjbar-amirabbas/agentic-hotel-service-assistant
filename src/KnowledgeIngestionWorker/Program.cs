using HotelGuestAgenticSupportPlatform.Common;
using HotelGuestAgenticSupportPlatform.KnowledgeService;
using HotelGuestAgenticSupportPlatform.LLM;
using HotelGuestAgenticSupportPlatform.Observability;
using HotelGuestAgenticSupportPlatform.Persistence;
using HotelGuestAgenticSupportPlatform.RAG;
using HotelGuestAgenticSupportPlatform.VectorStore;
using KnowledgeIngestionWorker;

var builder = Host.CreateApplicationBuilder(args);

builder.AddPlatformObservability();
builder.Services.Configure<KnowledgeIngestionOptions>(builder.Configuration.GetSection(KnowledgeIngestionOptions.SectionName));
builder.Services.AddHotelPersistence(builder.Configuration);
builder.Services.AddPlatformLlm(builder.Configuration);
builder.Services.AddVectorStore(builder.Configuration);
builder.Services.AddPlatformRag();
builder.Services.AddKnowledgeServices();
builder.Services.AddHostedService<Worker>();

var host = builder.Build();
await host.RunAsync();
