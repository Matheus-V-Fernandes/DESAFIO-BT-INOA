using System.Text.Json;

namespace StockQuoteAlert;

public class StockQuoteService(HttpClient httpClient, StockApiSettings settings) : IStockQuoteService
{
    public async Task<decimal> GetCurrentPriceAsync(string ticker, CancellationToken cancellationToken)
    {
        // Montagem do endpoint
        var url = $"{settings.BaseUrl.TrimEnd('/')}/{ticker}?token={settings.Token}";

        // Requisição GET
        using var response = await httpClient.GetAsync(url, cancellationToken);
        response.EnsureSuccessStatusCode();

        // Parse do JSON do stream de resposta
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);

        // Validação do retorno dos dados para o ativo
        var results = document.RootElement.GetProperty("results");
        if (results.GetArrayLength() == 0)
            throw new InvalidOperationException($"Ativo '{ticker}' não encontrado na API.");

        // Extração e retorno da cotação em decimal
        return results[0].GetProperty("regularMarketPrice").GetDecimal();
    }
}