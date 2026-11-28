# Stock Quote Alert (`stock-quote-alert`)

Aplicação console desenvolvida em **.NET 10 (C#)** para monitoramento contínuo de cotações de ativos da **B3** via linha de comando, com disparo automático de alertas por e-mail quando o preço ultrapassa os limiares definidos para venda ou compra.

---

## Funcionalidades Principais

* **Execução via CLI:** recebe o código do ativo e os preços-alvo por parâmetros (`<ATIVO> <PRECO_VENDA> <PRECO_COMPRA>`);
* **Validação de Entrada:**
  * Validação do formato do ticker da B3 via expressão regular (`^[A-Z]{4}\d{1,2}[A-Z]?$`, como `PETR4`, `VALE3` ou `MXRF11`);
  * Garantia de parsing numérico independente de localidade (`CultureInfo.InvariantCulture`), valores positivos e consistência lógica (`PRECO_COMPRA < PRECO_VENDA`).
* **Controle Anti-Spam (por Máquina de Estados):** uso de três estados (`Neutral`, `SellSent`, `BuySent`) para notificar apenas quando há cruzamento de faixa, evitando disparos repetidos enquanto o preço permanece no mesmo patamar;
* **Integração Real e Modo Simulador:**
  * **Modo API (`UseSimulator: false`):** consulta de cotações reais da B3 através da API [Brapi](https://brapi.dev/);
  * **Modo Simulador (`UseSimulator: true`):** geração de uma oscilação senoidal controlada em torno da faixa definida, permitindo validar o fluxo de alertas offline.
* **Resiliência e Encerramento:**
  * Isolamento de falhas transitórias de rede, API ou SMTP dentro do loop principal sem interromper o monitoramento, só atualizando o estado de envio após confirmação do SMTP;
  * Detecção de `Ctrl+C` via `CancellationTokenSource` para finalizar tarefas assíncronas e liberar recursos de forma limpa.

---

## Tecnologias Utilizadas

* **.NET 10.0 / C#**;
* **Microsoft.Extensions.Configuration** (`Json` e `Binder`) — para leitura e mapeamento tipado das configurações;
* **MailKit & MimeKit** — para construção de mensagens MIME e envio autenticado via SMTP com negociação automática de TLS (`SecureSocketOptions.Auto`);
* **System.Text.Json** — para leitura de respostas JSON via *stream*.

---

## Estrutura do Projeto

```text
DESAFIO-BT-INOA/
├── StockQuoteAlert.slnx
├── README.md
└── StockQuoteAlert/
    ├── StockQuoteAlert.csproj              # configuração de build e nome do executável (stock-quote-alert)
    ├── Program.cs                          # ponto de entrada, validação CLI, loop principal e máquina de estados
    ├── AppSettings.cs                      # modelos tipados de configuração (AppSettings, StockApiSettings, SmtpSettings)
    ├── IStockQuoteService.cs               # interface para fontes de cotação
    ├── StockQuoteService.cs                # implementação real via API HTTP (Brapi)
    ├── SimulationStockQuoteService.cs      # implementação simulada (onda senoidal) para testes
    ├── IAlertService.cs                    # interface para serviços de notificação
    ├── EmailService.cs                     # implementação de envio de alertas via SMTP (MailKit)
    ├── appsettings.json                    # configurações padrão versionadas 
    └── appsettings.Development.json        # sobrescrita local com credenciais reais (ignorado pelo Git)
```

---

## Pré-requisitos

* [.NET 10 SDK](https://dotnet.microsoft.com/download) instalado;
* Token gratuito da API [Brapi](https://brapi.dev/) (para consultas em modo real);
* Credenciais de um servidor SMTP (ex.: **Gmail** com *Senha de App* ou **Mailtrap** para testes em sandbox).

---

## Configuração

A aplicação utiliza configuração em camadas a partir do diretório do executável (`AppContext.BaseDirectory`):

1. `appsettings.json` (obrigatório, estrutura a base versionada no repositório);
2. `appsettings.Development.json` (opcional, sobrescreve apenas as chaves definidas localmente e é ignorado pelo `.gitignore`).

Para configurar credenciais sem expô-las no versionamento, deve-se criar e editar um arquivo `StockQuoteAlert/appsettings.Development.json`:

```json
{
  "DestinationEmail": "EMAIL@gmail.com",
  "CheckIntervalSeconds": 10,
  "UseSimulator": true,
  "StockApi": {
    "BaseUrl": "https://brapi.dev/api/quote",
    "Token": "TOKEN_API"
  },
  "Smtp": {
    "Host": "smtp.gmail.com",
    "Port": 587,
    "Username": "USERNAME",
    "Password": "PASSWORD",
    "FromEmail": "alertas@b3monitor.local",
    "FromName": "Stock Quote Alert"
  }
}
```

### Parâmetros de Configuração

| Chave | Descrição |
| :--- | :--- |
| `DestinationEmail` | Endereço de e-mail que receberá os alertas de compra e venda. |
| `CheckIntervalSeconds` | Intervalo (em segundos) entre cada consulta de cotação. |
| `UseSimulator` | `true` ativa o simulador senoidal; `false` consulta a API externa. |
| `StockApi:BaseUrl` | URL base do endpoint de cotações (padrão: `https://brapi.dev/api/quote`). |
| `StockApi:Token` | Token de autenticação da API de cotações. |
| `Smtp:Host` / `Port` | Endereço e porta do servidor SMTP (ex.: `smtp.gmail.com` na porta `587`). |
| `Smtp:Username` / `Password` | Credenciais de autenticação SMTP. |
| `Smtp:FromEmail` / `FromName` | E-mail e nome de exibição do remetente nas mensagens enviadas (com `smtp.gmail.com`, `FromEmail` deve ser o mesmo endereço de `Username`). |

---

## Como Compilar e Executar

### 1. Execução no ambiente de desenvolvimento

A partir da pasta `StockQuoteAlert/`:

```bash
dotnet run -- PETR4 22.67 22.59
```

### 2. Geração e execução do binário diretamente

Para gerar o executável compilado (`stock-quote-alert.exe` no Windows ou `stock-quote-alert` no Linux/macOS):

```bash
dotnet build -c Release
```

Em seguida, deve-se executar o binário gerado na pasta de saída (`bin/Release/net10.0/`):

**Windows (CMD / PowerShell):**
```powershell
stock-quote-alert.exe PETR4 22.67 22.59
```

**Linux / macOS:**
```bash
./stock-quote-alert PETR4 22.67 22.59
```

### Exemplo de Saída no Terminal

```text
Monitorando PETR4 [SIMULADOR] | Venda > 22.67 | Compra < 22.59
[Ctrl+C] Sair

[19:40:10] PETR4: R$ 22.63
[19:40:15] PETR4: R$ 22.67
[19:40:20] PETR4: R$ 22.69
                            [!] Preço de PETR4 acima de R$ 22.67, convém VENDER.
                            E-mail de VENDA enviado para EMAIL@gmail.com.
[19:40:25] PETR4: R$ 22.68
[19:40:30] PETR4: R$ 22.65
                            [-] Preço de PETR4 retornou para a faixa NEUTRA.
[19:40:35] PETR4: R$ 22.57
                            [!] Preço de PETR4 abaixo de R$ 22.59, convém COMPRAR.
                            E-mail de COMPRA enviado para EMAIL@gmail.com.
```

---

## Decisões Arquiteturais

* **Desacoplamento por Interfaces (`IStockQuoteService` e `IAlertService`):** procura separar o monitoramento das integrações externas, permitindo trocar a fonte das cotações (API ou simulador) e adicionar novos meios de envio de alertas (mensageiros, SMS) sem modificar a regra central;
* **Precisão Financeira (`decimal`):** os preços e cálculos de limiar utilizam o tipo `decimal` com `CultureInfo.InvariantCulture`, evitando erros de ponto flutuante (`double`/`float`);
* **Gerenciamento de Conexões:** o `HttpClient` é instanciado uma única vez com *timeout* explícito de 10 segundos para evitar exaustão de *sockets*, enquanto o `SmtpClient` abre e encerra a sessão sob demanda a cada disparo para evitar desconexões por ociosidade entre alertas espaçados;
* **Comportamento no Limiar:** a transição para o estado `Neutral` ocorre assim que o preço retorna ao intervalo `[PRECO_COMPRA, PRECO_VENDA]`, respeitando os parâmetros informados na linha de comando.

---
## Possíveis Melhorias Futuras

- **Simulador Modulado por Regimes (`SimulationStockQuoteService`):** evolução da senoide simples atual para uma função composta, fazendo com que o preço simulado oscile algumas vezes em torno do limiar de venda, desça para oscilar em torno do limiar de compra e alterne entre ambos sucessivamente (reproduzindo um cenário realista de trepidação no preço-alvo);
- **Histerese e *Cooldown* Configuráveis:** introdução de parâmetros opcionais no `appsettings.json` (como uma margem de recuo para rearmar o estado `Neutral` ou janela de silêncio entre disparos) para mitigar alertas repetidos caso a cotação oscile repetidamente sobre um mesmo limiar;
- **Novos Canais de Notificação:** implementar novos adaptadores para `IAlertService` (como Telegram ou Discord), permitindo notificações multicanal sem alterar a lógica central de monitoramento.

---
## Uso de Inteligência Artificial

Em conformidade com as regras do desafio, o projeto contou com o apoio do **Google Gemini** exclusivamente como ferramenta auxiliar, mantendo integralmente sob autoria humana a arquitetura da solução e a lógica de negócio.

### Decisões Técnicas e Autoria
* **Arquitetura e Desacoplamento:** definição de interfaces `IStockQuoteService` e `IAlertService` para isolar a regra de monitoramento dos detalhes de infraestrutura (HTTP/SMTP), permitindo a extensão futura para outros canais de notificação;
* **Lógica de Monitoramento e Resiliência:** modelagem da máquina de estados finitos (`AlertState`) para prevenção de *spam* de alertas, tratamento de falhas transitórias sem interrupção do ciclo de consulta e encerramento via `CancellationToken`;
* **Precisão e Segurança:** uso de `decimal` com `CultureInfo.InvariantCulture` para cálculos financeiros, validação de ativos da B3 via expressão regular e isolamento de credenciais em camadas de configuração (`appsettings.Development.json`);
* **Simulador Offline:** implementação do `SimulationStockQuoteService` baseado em onda senoidal para validar cruzamentos de limiares de compra, venda e zona neutra.

### Finalidade do Apoio da Ferramenta
* **Mapeamento dos tópicos principais para o desafio:** indicação dos conteúdos de C# e .NET a serem pesquisados, bem como de computação em geral a serem revisados;
* **Qualidade e Clareza:** apoio na revisão do código implementado e checagem final de higiene do repositório (por exemplo, da organização estrutural do `README.md`).
