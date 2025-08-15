using CalculadoraSQIA.Api.Data;
using CalculadoraSQIA.Api.DTOs;
using CalculadoraSQIA.Api.Models;
using CalculadoraSQIA.Api.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Threading.Tasks;
using Xunit;

public class CalculoServiceTests
{
    [Fact]
    public async Task CalcularAsync_DeveRetornarResultadoEsperado()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: "CalculoTestDB")
            .Options;

        using var context = new AppDbContext(options);

        context.Cotacoes.AddRange(
            new Cotacao { Data = new DateOnly(2025, 3, 13), Indexador = "SQI", Valor = 12.00m },
            new Cotacao { Data = new DateOnly(2025, 3, 14), Indexador = "SQI", Valor = 12.50m },
            new Cotacao { Data = new DateOnly(2025, 3, 17), Indexador = "SQI", Valor = 11.00m },
            new Cotacao { Data = new DateOnly(2025, 3, 18), Indexador = "SQI", Valor = 12.20m },
            new Cotacao { Data = new DateOnly(2025, 3, 19), Indexador = "SQI", Valor = 13.00m },
            new Cotacao { Data = new DateOnly(2025, 3, 20), Indexador = "SQI", Valor = 12.40m },
            new Cotacao { Data = new DateOnly(2025, 3, 21), Indexador = "SQI", Valor = 12.70m }
        );
        context.SaveChanges();

        var businessDayService = new BusinessDayService(); 
        var logger = LoggerFactory.Create(b => b.AddConsole()).CreateLogger<CalculoService>();

        var service = new CalculoService(context, businessDayService, logger);

        var request = new CalculoRequest(
            ValorAplicado: 10000m,
            DataAplicacao: new DateOnly(2025, 3, 13),
            DataFinal: new DateOnly(2025, 3, 21),
            Indexador: "SQI"
        );

        // Act
        var result = await service.CalcularAsync(request);

        // Assert
        Assert.Equal(1.00274063296722m, result.FatorAcumulado, 14);
        Assert.Equal(10027.40m, result.ValorAtualizado, 2);
        Assert.Equal(6, result.DiasUteisConsiderados);
    }
}
