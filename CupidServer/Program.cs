using CupidServer.Hubs;
using CupidServer.Services;

var builder = WebApplication.CreateBuilder(args);

// port
builder.WebHost.UseUrls("http://localhost:5000");

// Registracija SignalR-a
builder.Services.AddSignalR();

// PersonService kao Singleton
builder.Services.AddSingleton<PersonService>();

// CupidBackgroundService automatski timer koji salje pisma
builder.Services.AddHostedService<CupidBackgroundService>();

var app = builder.Build();

// SignalR endpoint
app.MapHub<CupidHub>("/cupidHub");

app.Run();