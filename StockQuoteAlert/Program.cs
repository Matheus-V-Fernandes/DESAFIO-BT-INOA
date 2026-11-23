using System.Globalization;
using Microsoft.Extensions.Configuration;
using StockQuoteAlert;

// Validação dos argumentos
if (args.Length < 3 ||
    !decimal.TryParse(args[1], NumberStyles.Number, CultureInfo.InvariantCulture, out var sellPrice) ||
    !decimal.TryParse(args[2], NumberStyles.Number, CultureInfo.InvariantCulture, out var buyPrice)){

    Console.WriteLine("Uso: stock-quote-alert.exe <ATIVO> <PRECO_VENDA> <PRECO_COMPRA>");
    Console.WriteLine("Exemplo: stock-quote-alert.exe PETR4 22.67 22.59");
    return;
}

// Validação dos preços para compra e venda do ativo
if (buyPrice >= sellPrice){
    Console.WriteLine("Erro: O preço de compra deve ser menor que o preço de venda.");
    return;
}

// Ativo da B3
var ticker = args[0].Trim().ToUpperInvariant();

// Leitura do arquivo de configuração
var configuration = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
    .AddJsonFile("appsettings.Development.json", optional: true, reloadOnChange: false)
    .Build();

// Mapeamento do JSON para a classe AppSettings
var settings = configuration.Get<AppSettings>()
    ?? throw new InvalidOperationException("Não foi possível carregar o arquivo appsettings.json.");

Console.WriteLine($"Monitorando {ticker} | Venda > {sellPrice:F2} | Compra < {buyPrice:F2}");