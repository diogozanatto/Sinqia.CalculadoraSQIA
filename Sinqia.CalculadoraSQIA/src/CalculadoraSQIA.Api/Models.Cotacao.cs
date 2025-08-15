namespace CalculadoraSQIA.Api.Models;

public class Cotacao
{
    public int Id { get; set; }
    public DateOnly Data { get; set; } // data de divulgação
    public string Indexador { get; set; } = "SQI";
    public decimal Valor { get; set; } // taxa anual em % a.a. (ex.: 12.50)
}
