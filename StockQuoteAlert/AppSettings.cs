namespace StockQuoteAlert;

public class AppSettings
{
    public string DestinationEmail { get; set; } = string.Empty;
    public int CheckIntervalSeconds { get; set; } = 15;
    public bool UseSimulator { get; set; } = false;
    public StockApiSettings StockApi { get; set; } = new();
    public SmtpSettings Smtp { get; set; } = new();
}

public class StockApiSettings
{
    public string BaseUrl { get; set; } = string.Empty;
    public string Token { get; set; } = string.Empty;
}

public class SmtpSettings
{
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string FromEmail { get; set; } = string.Empty;
    public string FromName { get; set; } = string.Empty;
}