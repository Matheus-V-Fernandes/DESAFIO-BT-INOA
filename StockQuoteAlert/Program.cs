using System.Globalization;
using Microsoft.Extensions.Configuration;
using System.Text.RegularExpressions;
using StockQuoteAlert;


// Validação dos argumentos
if (args.Length < 3 ||
    !decimal.TryParse(args[1], NumberStyles.Number, CultureInfo.InvariantCulture, out var sellPrice) ||
    !decimal.TryParse(args[2], NumberStyles.Number, CultureInfo.InvariantCulture, out var buyPrice))
{

    Console.WriteLine("Uso: stock-quote-alert.exe <ATIVO> <PRECO_VENDA> <PRECO_COMPRA>");
    Console.WriteLine("Exemplo: stock-quote-alert.exe PETR4 22.67 22.59");
    return;
}

// Ativo da B3
var ticker = args[0].Trim().ToUpperInvariant();

// Validação do formato do ticker da B3
if (!Regex.IsMatch(ticker, @"^[A-Z]{4}\d{1,2}[A-Z]?$"))
{
    Console.WriteLine($"Erro: '{ticker}' não corresponde a um código válido da B3 (ex: PETR4, MXRF11).");
    return;
}

// Validação dos preços para compra e venda do ativo
if (buyPrice <= 0 || sellPrice <= 0)
{
    Console.WriteLine("Erro: Os preços de compra e venda devem ser maiores que zero.");
    return;
}
if (buyPrice >= sellPrice)
{
    Console.WriteLine("Erro: O preço de compra deve ser menor que o preço de venda.");
    return;
}

// Leitura do arquivo de configuração
var configuration = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
    .AddJsonFile("appsettings.Development.json", optional: true, reloadOnChange: false)
    .Build();

// Mapeamento do JSON para a classe AppSettings
var settings = configuration.Get<AppSettings>()
    ?? throw new InvalidOperationException("Não foi possível carregar o arquivo appsettings.json.");

// Configuração de cancelamento para encerrar o loop principal com Ctrl+C
using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    cts.Cancel();
};

// Instanciamento do HttpClient com timeout de 10 segundos
using var httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };

// Instanciamento do serviço de cotação
IStockQuoteService quoteService = settings.UseSimulator
    ? new SimulationStockQuoteService(buyPrice, sellPrice)
    : new StockQuoteService(httpClient, settings.StockApi);

// Instanciamento do serviço de envio de alertas por e-mail
IAlertService emailService = new EmailService(settings.Smtp, settings.DestinationEmail);

// Inicialização do estado para controle anti-spam
var lastAlert = AlertState.Neutral;

var interval = TimeSpan.FromSeconds(settings.CheckIntervalSeconds);
var mode = settings.UseSimulator ? "SIMULADOR" : "API";

Console.WriteLine($"Monitorando {ticker} [{mode}] | Venda > {sellPrice:F2} | Compra < {buyPrice:F2}");
Console.WriteLine("[Ctrl+C] Sair\n");

// Loop principal de consulta da cotação
while (!cts.Token.IsCancellationRequested)
{
    try
    {
        var currentPrice = await quoteService.GetCurrentPriceAsync(ticker, cts.Token);
        Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {ticker}: R$ {currentPrice:F2}");

        // Monitoramento de mudanças de faixa
        if (currentPrice > sellPrice)
        {
            if (lastAlert != AlertState.SellSent)
            {
                // Envio do alerta de venda (no caso, para um e-mail)
                await emailService.SendAlertAsync(
                    subject: $"[ALERTA DE VENDA] {ticker} atingiu R$ {currentPrice:F2}",
                    body: $"A cotação de {ticker} subiu para R$ {currentPrice:F2}, ultrapassando o limiar de venda de R$ {sellPrice:F2}.",
                    cts.Token);

                Console.WriteLine($"                            [!] Preço de {ticker} acima de R$ {sellPrice:F2}, convém VENDER.");
                Console.WriteLine($"                            E-mail de VENDA enviado para {settings.DestinationEmail}.");
                lastAlert = AlertState.SellSent;
            }
        }
        else if (currentPrice < buyPrice)
        {
            if (lastAlert != AlertState.BuySent)
            {   
                // Envio do alerta de compra (no caso, para um e-mail)
                await emailService.SendAlertAsync(
                    subject: $"[ALERTA DE COMPRA] {ticker} atingiu R$ {currentPrice:F2}",
                    body: $"A cotação de {ticker} caiu para R$ {currentPrice:F2}, ultrapassando o limiar de compra de R$ {buyPrice:F2}.",
                    cts.Token);

                Console.WriteLine($"                            [!] Preço de {ticker} abaixo de R$ {buyPrice:F2}, convém COMPRAR.");
                Console.WriteLine($"                            E-mail de COMPRA enviado para {settings.DestinationEmail}.");
                lastAlert = AlertState.BuySent;
            }
        }
        else if (lastAlert != AlertState.Neutral)
        {
            Console.WriteLine($"                            [-] Preço de {ticker} retornou para a faixa NEUTRA.");
            lastAlert = AlertState.Neutral;
        }

    }
    catch (Exception ex)
    {
        Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Erro ao processar alerta: {ex.Message}");
    }
    try
    {
        await Task.Delay(interval, cts.Token);
    }
    catch (OperationCanceledException)
    {
        break; // Encerramento com Ctrl+C
    }
}
// Última condição notificada (propósito anti-spam)
enum AlertState
{
    Neutral,
    BuySent,
    SellSent
}