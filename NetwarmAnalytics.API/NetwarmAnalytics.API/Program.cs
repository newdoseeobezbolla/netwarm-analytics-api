using Microsoft.EntityFrameworkCore;
using NetwarmAnalytics.API.Data;
using NetwarmAnalytics.API.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Регистрация контекста БД (Npgsql PostgreSQL / InMemory для прототипа)
builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseInMemoryDatabase("NetwarmAnalyticsDb"));

// Конфигурация DI-контейнера: связывание абстракций и реализаций
builder.Services.AddScoped<INetwarmRepository, NetwarmRepository>();
builder.Services.AddScoped<IBalanceCalculator, BalanceCalculator>();

var app = builder.Build();
app.UseSwagger();
app.UseSwaggerUI();
app.MapControllers();
app.Run();
