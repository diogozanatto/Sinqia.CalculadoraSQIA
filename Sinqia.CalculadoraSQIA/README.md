# Calculadora SQIA (API .NET 8)

API REST que calcula o **fator acumulado** e o **valor atualizado** de uma aplicação com indexador pós-fixado, usando convenção brasileira **BUS/252** (juros compostos) com regras de arredondamento/truncamento.

## Como rodar

1) **Pré-requisitos**: .NET 8 SDK
2) Crie o banco SQLite e alimente as cotações (opcional: já funciona com InMemory para testes):
```bash
mkdir -p src/CalculadoraSQIA.Api/data
sqlite3 src/CalculadoraSQIA.Api/data/calculadora.db < scripts/cotacao.sql
```
3) Rodar a API:
```bash
dotnet restore
dotnet run --project src/CalculadoraSQIA.Api
```
4) Swagger: http://localhost:5000/swagger

## Endpoint

`POST /api/calculo`

Request:
```json
{
  "valorAplicado": 10000.0,
  "dataAplicacao": "2025-03-13",
  "dataFinal": "2025-03-21",
  "indexador": "SQI"
}
```

Response (exemplo):
```json
{
  "fatorAcumulado": 1.00274063296722,
  "valorAtualizado": 10027.406329,
  "diasUteisConsiderados": 5,
  "detalhes": [
    {
      "dataReferencia": "2025-03-14",
      "taxaAnual": 12.50,
      "fatorDiario": 1.00044982,
      "fatorAcumulado": 1.0004498200000000,
      "valorAtualizado": 10004.4982
    }
    // ...
  ]
}
```

## Regras de negócio

- Primeiro dia **não** tem rentabilidade (inicia no dia útil seguinte à aplicação).
- Para o dia *t*, usa-se a **taxa divulgada no dia útil anterior** (*t-1*).
- Consideram-se somente **dias úteis** (Sábado/Domingo fora). Feriados podem ser agregados futuramente via tabela de calendário.
- Cálculo do **fator diário**: `round((1 + taxaAnual/100)^(1/252), 8)` (half-up).
- **Fator acumulado**: produtório dos fatores diários do período, **truncado em 16** casas decimais.
- **Valor atualizado**: `trunc(ValorAplicado * FatorAcumulado, 8)`.

## Observabilidade

- **Serilog** para logs estruturados.
- **OpenTelemetry** (AspNetCore + HttpClient) com exportador de console (pode trocar por OTLP/Prometheus).

## Testes

- `xUnit` cobrindo arredondamento/truncamento e uso de taxa do dia útil anterior.
- Banco **InMemory** para testes rápidos.

## Diagrama (Mermaid)

```mermaid
flowchart LR
  subgraph Client
    A[App/Front] -->|POST /api/calculo| B(API)
  end
  subgraph Backend
    B(API .NET 8)
    B --> S[Service de Cálculo]
(arredonda/trunca, BUS/252)
    S --> C[(SQLite Cotacao)]
    B --> O[Observability]
Serilog + OpenTelemetry
  end
```

## Decisões e Trade-offs

- **SQLite + EF Core**: simples e portável. Em produção, trocar por Postgres/SQL Server; manter EF para portabilidade.
- **Regra T-1** embutida: serviço busca a taxa do dia útil anterior; fallback para última disponível antes da data (defensivo).
- **Precisão Decimal**: usa `decimal` + `Math.Round(AwayFromZero)` e truncamento manual para obedecer às casas exigidas.
- **Escalabilidade**: stateless; pode escalar horizontalmente (K8s). Cache de cotações (e.g., MemoryCache/Redis) é plugável.
- **Observabilidade**: OpenTelemetry pronto para OTLP; dashboards em Prometheus/Grafana/Elastic podem ser adicionados.
```

