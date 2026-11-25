namespace StockQuoteAlert;

public class SimulationStockQuoteService(decimal buyPrice, decimal sellPrice) : IStockQuoteService
{
    private int step;

    public Task<decimal> GetCurrentPriceAsync(string ticker, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var midpoint = (buyPrice + sellPrice) / 2m; // Ponto central da faixa neutra entre compra e venda
        var radius = (sellPrice - buyPrice) / 2m; // Distância do midpoint até as referências de compra e venda
        var amplitude = radius + Math.Max(0.02m, radius * 0.5m); // Alcance máximo da oscilação, somando margem extra

        var wave = (decimal)Math.Sin(step * 0.7); // Onda senoidal de período (2*pi)/0.7 = 8.97 (~9 chamadas)
        var simulatedPrice = Math.Round(midpoint + (amplitude * wave), 2);

        step++;
        return Task.FromResult(simulatedPrice);
    }
}