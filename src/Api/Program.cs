using Microsoft.EntityFrameworkCore;
using SmtYield.Api;
using SmtYield.Domain;
using SmtYield.Infrastructure;
using SmtYield.Simulator;

var builder = WebApplication.CreateBuilder(args);

// ---- Services ----
builder.Services.AddDbContext<SmtDbContext>(o =>
    o.UseSqlite(builder.Configuration.GetConnectionString("Default") ?? "Data Source=smt.db"));

builder.Services.AddScoped<IEventRepository, EventRepository>();
builder.Services.AddSingleton<IRealtimePublisher, SignalRPublisher>();
builder.Services.AddHostedService<LineSimulator>();

builder.Services.AddSignalR();
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.AllowAnyHeader().AllowAnyMethod().SetIsOriginAllowed(_ => true).AllowCredentials()));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// ---- Middleware ----
app.UseCors();
app.UseSwagger();
app.UseSwaggerUI();

// ---- DB Init ----
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<SmtDbContext>();
    await db.Database.EnsureCreatedAsync();
}

// ---- Endpoints ----
app.MapYieldEndpoints();
app.MapHub<YieldHub>("/yieldHub");

app.MapGet("/", () => Results.Redirect("/swagger"));
app.MapGet("/healthz", () => Results.Ok(new { status = "ok", at = DateTime.UtcNow }));

app.Run();
