namespace StockQuoteAlert;

public interface IAlertService
{
    Task SendAlertAsync(string subject, string body, CancellationToken cancellationToken);
}