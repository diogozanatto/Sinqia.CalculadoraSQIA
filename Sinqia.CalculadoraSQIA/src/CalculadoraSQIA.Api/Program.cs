using CalculadoraSQIA.Api.Data;
using CalculadoraSQIA.Api.Services;
using CalculadoraSQIA.Api.DTOs;
using Microsoft.EntityFrameworkCore;
using Serilog;
using OpenTelemetry.Trace;
using OpenTelemetry.Resources;

var builder = WebApplication.CreateBuilder(args);

// Serilog
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .CreateLogger();

builder.Host.UseSerilog();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Sqlite")));

builder.Services.AddScoped<CalculoService>();
builder.Services.AddSingleton<BusinessDayService>();

builder.Services.AddOpenTelemetry()
    .WithTracing(tpb => tpb
        .SetResourceBuilder(ResourceBuilder.CreateDefault().AddService("CalculadoraSQIA.Api"))
        .AddAspNetCoreInstrumentation()
        .AddHttpClientInstrumentation()
        .AddConsoleExporter());

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.UseSerilogRequestLogging();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapGet("/", () => Results.Redirect("/swagger"));

app.MapPost("/api/calculo", async (CalculoRequest request, CalculoService service) =>
{
    if (request.ValorAplicado <= 0)
        return Results.BadRequest("ValorAplicado deve ser maior que zero.");
    if (request.DataFinal <= request.DataAplicacao)
        return Results.BadRequest("DataFinal deve ser posterior à DataAplicacao.");
    if (string.IsNullOrWhiteSpace(request.Indexador))
        request = request with { Indexador = "SQI" };

    var res = await service.CalcularAsync(request);
    return Results.Ok(res);
})
.WithName("CalcularPosFixado")
.Produces<CalculoResponse>(StatusCodes.Status200OK)
.Produces(StatusCodes.Status400BadRequest);

app.Run();
