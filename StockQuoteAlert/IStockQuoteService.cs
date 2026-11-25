namespace StockQuoteAlert;

public interface IStockQuoteService
{
    Task<decimal> GetCurrentPriceAsync(string ticker, CancellationToken cancellationToken);
}