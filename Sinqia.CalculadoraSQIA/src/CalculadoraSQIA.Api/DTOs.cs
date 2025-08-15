namespace CalculadoraSQIA.Api.DTOs;

public record CalculoRequest(
    decimal ValorAplicado,
    DateOnly DataAplicacao,
    DateOnly DataFinal,
    string? Indexador = "SQI"
);

public record CalculoResponse(
    decimal FatorAcumulado,   
    decimal ValorAtualizado,  
    int DiasUteisConsiderados,
    List<DetalheDiario> Detalhes
);

public record DetalheDiario(
    DateOnly DataReferencia,
    decimal TaxaAnual,
    decimal FatorDiario,      
    decimal FatorAcumulado,   
    decimal ValorAtualizado   
);
