using CalculadoraSQIA.Api.Data;
using CalculadoraSQIA.Api.DTOs;
using Microsoft.EntityFrameworkCore;

namespace CalculadoraSQIA.Api.Services;

public class CalculoService(AppDbContext db, BusinessDayService calendar, ILogger<CalculoService> logger)
{
    private const int BUS_DAYS = 252;

    public async Task<CalculoResponse> CalcularAsync(CalculoRequest req)
    {
        logger.LogInformation(
            "Iniciando cálculo. Valor {Valor}, Aplicação {Ini}, Final {Fim}, Indexador {Idx}",
            req.ValorAplicado, req.DataAplicacao, req.DataFinal, req.Indexador
        );

        var detalhes = new List<DetalheDiario>();
        decimal fatorAcum = 1m;
        var diasUteis = 0;

        // Primeiro dia não rende: começamos no dia seguinte da aplicação
        var inicio = req.DataAplicacao.AddDays(1);

        // Inclui o dia final no cálculo
        foreach (var dia in calendar.BusinessDaysExclusive(inicio, req.DataFinal.AddDays(1)))
        {
            diasUteis++;

            // Sempre taxa do dia útil anterior
            var dataBase = calendar.PreviousBusinessDay(dia);

            var taxa = await ObterTaxaAsync(dataBase, req.Indexador ?? "SQI");
            if (taxa is null)
            {
                // Fallback: taxa mais recente anterior ao diaBase
                taxa = await ObterUltimaTaxaAnteriorAsync(dataBase, req.Indexador ?? "SQI");
                if (taxa is null)
                    throw new InvalidOperationException(
                        $"Não há cotação disponível para {dataBase:yyyy-MM-dd} ou anteriores para {req.Indexador}."
                    );
            }

            var fatorDiario = Round8(DiarioDeAnual(taxa.Value));
            fatorAcum = Trunc16(fatorAcum * fatorDiario);
            var valorAtual = Trunc8(req.ValorAplicado * fatorAcum);

            detalhes.Add(new DetalheDiario(dia, taxa.Value, fatorDiario, fatorAcum, valorAtual));
        }

        var resp = new CalculoResponse(
            FatorAcumulado: fatorAcum,
            ValorAtualizado: Trunc8(req.ValorAplicado * fatorAcum),
            DiasUteisConsiderados: diasUteis,
            Detalhes: detalhes
        );

        logger.LogInformation(
            "Cálculo concluído. FatorAcumulado={Fator}, ValorAtualizado={Valor} DiasUteis={Dias}",
            resp.FatorAcumulado, resp.ValorAtualizado, resp.DiasUteisConsiderados
        );

        return resp;
    }

    private static decimal DiarioDeAnual(decimal taxaAnualPercent)
    {
        // fator diário = (1 + taxaAnual/100)^(1/252)
        var anual = 1m + (taxaAnualPercent / 100m);
        var daily = (decimal)Math.Pow((double)anual, 1.0 / BUS_DAYS);
        return daily;
    }

    private static decimal Round8(decimal v) => Math.Round(v, 8, MidpointRounding.AwayFromZero);
    private static decimal Trunc8(decimal v) => Math.Truncate(v * 100000000m) / 100000000m;
    private static decimal Trunc16(decimal v) => Math.Truncate(v * 10000000000000000m) / 10000000000000000m;

    private async Task<decimal?> ObterTaxaAsync(DateOnly data, string indexador)
    {
        return await db.Cotacoes
            .Where(c => c.Indexador == indexador && c.Data == data)
            .Select(c => (decimal?)c.Valor)
            .FirstOrDefaultAsync();
    }

    private async Task<decimal?> ObterUltimaTaxaAnteriorAsync(DateOnly data, string indexador)
    {
        return await db.Cotacoes
            .Where(c => c.Indexador == indexador && c.Data <= data)
            .OrderByDescending(c => c.Data)
            .Select(c => (decimal?)c.Valor)
            .FirstOrDefaultAsync();
    }
}
