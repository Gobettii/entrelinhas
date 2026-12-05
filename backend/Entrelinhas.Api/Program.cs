using Entrelinhas.Api.Data;
using Entrelinhas.Api.Services;
using Entrelinhas.Api.Services.Chatbot;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services.AddControllers();

builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection"));
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("PermitirFrontend", policy =>
    {
        policy.WithOrigins("http://localhost:5173")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

builder.Services.AddScoped<IClienteService, ClienteService>();
builder.Services.AddScoped<ILivroService, LivroService>();
builder.Services.AddScoped<ICupomService, CupomService>();
builder.Services.AddScoped<IPedidoService, PedidoService>();
builder.Services.AddScoped<ITrocaService, TrocaService>();
builder.Services.AddScoped<INotificacaoService, NotificacaoService>();
builder.Services.AddScoped<IEstoqueService, EstoqueService>();
builder.Services.AddScoped<ICarrinhoService, CarrinhoService>();
builder.Services.AddScoped<IAnaliseService, AnaliseService>();
builder.Services.AddScoped<ISeedAnaliseService, SeedAnaliseService>();
builder.Services.AddScoped<IPreferenciaService, PreferenciaService>();
builder.Services.AddScoped<CandidatosService>();
builder.Services.Configure<OllamaOptions>(builder.Configuration.GetSection("Ollama"));
builder.Services.AddHttpClient<IOllamaClient, OllamaClient>((sp, http) =>
{
    var opcoes = sp.GetRequiredService<IOptions<OllamaOptions>>().Value;
    http.BaseAddress = new Uri(opcoes.BaseUrl);
    http.Timeout = TimeSpan.FromSeconds(opcoes.TimeoutSegundos);
});
builder.Services.AddScoped<ChatService>();
builder.Services.AddScoped<ChatbotSeeder>();
builder.Services.AddScoped<DatasetService>();
builder.Services.AddScoped<FeedbackSeeder>();
builder.Services.AddScoped<FeedbackService>();
builder.Services.AddScoped<VendasV2Seeder>();
builder.Services.AddScoped<AvaliadorManual>();
builder.Services.AddScoped<LimpezaApresentacao>();

var app = builder.Build();

// Valor que vem logo depois de uma opção de linha de comando (null se ausente ou se o próximo item for outra opção)
string? ValorDe(string opcao)
{
    var i = Array.IndexOf(args, opcao);
    return i >= 0 && i + 1 < args.Length && !args[i + 1].StartsWith("--") ? args[i + 1] : null;
}

// Limpa o chat dos clientes da apresentação (S001/S002). Sem --confirmar é só simulação.
if (args.Contains("--limpar-chat-apresentacao"))
{
    if (!app.Environment.IsDevelopment())
    {
        Console.WriteLine("A limpeza do chat da apresentação só roda no ambiente Development.");
        return;
    }

    using var escopoLimpeza = app.Services.CreateScope();
    var limpeza = escopoLimpeza.ServiceProvider.GetRequiredService<LimpezaApresentacao>();
    var clientesLimpeza = string.Join(" e ", ChatbotSeedDados.ClientesDaApresentacao);
    if (!args.Contains("--confirmar"))
    {
        var c = await limpeza.ContarAsync();
        Console.WriteLine($"Simulação (nada foi apagado) para {clientesLimpeza}: {c.MensagensChat} mensagens de chat, " +
            $"{c.FeedbacksResposta} avaliações e {c.PreferenciasConversa} preferências com origem Conversa.");
        Console.WriteLine("Para apagar, rode de novo com --confirmar.");
    }
    else
    {
        var c = await limpeza.LimparAsync();
        Console.WriteLine($"Apagado de {clientesLimpeza}: {c.MensagensChat} mensagens de chat, {c.FeedbacksResposta} avaliações " +
            $"e {c.PreferenciasConversa} preferências com origem Conversa.");
    }
    return;
}

// Leva as decisões da planilha de revisão para um jsonl NOVO (só lê e grava arquivos; não usa o banco)
if (args.Contains("--aplicar-revisao"))
{
    if (!app.Environment.IsDevelopment())
    {
        Console.WriteLine("A aplicação da revisão só roda no ambiente Development.");
        return;
    }

    var csvRevisao = ValorDe("--aplicar-revisao");
    var jsonlRevisao = ValorDe("--jsonl");
    var revisor = ValorDe("--revisor");
    if (csvRevisao is null || jsonlRevisao is null || revisor is null)
    {
        Console.WriteLine("Uso: --aplicar-revisao <feedback-revisao.csv> --jsonl <feedback-revisao.jsonl> --revisor <nome>");
        Environment.ExitCode = 1;
        return;
    }

    try
    {
        var r = await RevisaoFeedback.AplicarAsync(csvRevisao, jsonlRevisao, revisor);
        Console.WriteLine($"Revisão aplicada: {r.Linhas} linhas, {r.Aprovadas} aprovadas, {r.NaoAprovadas} não aprovadas, {r.SemDecisao} sem decisão");
        if (r.ForaDoCsv > 0) Console.WriteLine($"{r.ForaDoCsv} linhas do jsonl não estavam na planilha e foram mantidas como estavam.");
        Console.WriteLine($"Arquivo: {r.Arquivo}");
    }
    catch (Exception ex) when (ex is InvalidOperationException or System.Text.Json.JsonException)
    {
        Console.WriteLine($"Revisão não aplicada: {ex.Message}");
        Environment.ExitCode = 1;
    }
    return;
}

// Avaliação manual de um modelo: o pipeline do chat, sem gravar nada no banco
if (args.Contains("--avaliar-manual"))
{
    if (!app.Environment.IsDevelopment())
    {
        Console.WriteLine("A avaliação manual só roda no ambiente Development.");
        return;
    }

    var csvAvaliacao = ValorDe("--avaliar-manual");
    var modeloAvaliado = ValorDe("--modelo");
    if (csvAvaliacao is null || modeloAvaliado is null)
    {
        Console.WriteLine("Uso: --avaliar-manual <avaliacao-manual.csv> --modelo <nome no Ollama> [--saida <pasta>]");
        Environment.ExitCode = 1;
        return;
    }
    var pastaAvaliacao = ValorDe("--saida") ?? Path.Combine(Directory.GetCurrentDirectory(), "avaliacao-saida");

    try
    {
        using var escopoAvaliacao = app.Services.CreateScope();
        var avaliador = escopoAvaliacao.ServiceProvider.GetRequiredService<AvaliadorManual>();
        var linhasAvaliacao = await avaliador.AvaliarAsync(csvAvaliacao, modeloAvaliado);
        var resumoAvaliacao = AvaliadorManual.Resumir(modeloAvaliado, linhasAvaliacao, DateTime.UtcNow);
        var (arquivoCsv, arquivoResumo) = await AvaliadorManual.GravarAsync(pastaAvaliacao, modeloAvaliado, linhasAvaliacao, resumoAvaliacao);

        var g = resumoAvaliacao.Geral;
        Console.WriteLine($"Avaliação de {modeloAvaliado}: {g.Total} perguntas; JSON válido {g.PctJsonValido}%; válido na 1ª tentativa {g.PctValido1aTentativa}%; " +
            $"válido com a nova tentativa {g.PctValidoFinal}%; tipo correto {g.PctTipoCorreto}%; tempo médio {g.TempoMedioMs} ms.");
        Console.WriteLine($"Arquivos: {arquivoCsv} e {arquivoResumo}");
    }
    catch (InvalidOperationException ex)
    {
        Console.WriteLine($"Avaliação não executada: {ex.Message}");
        Environment.ExitCode = 1;
    }
    return;
}

// Compara resumos de avaliação (só lê arquivos; não usa o banco)
if (args.Contains("--comparar"))
{
    if (!app.Environment.IsDevelopment())
    {
        Console.WriteLine("A comparação só roda no ambiente Development.");
        return;
    }

    var arquivosResumo = args.SkipWhile(a => a != "--comparar").Skip(1).TakeWhile(a => !a.StartsWith("--")).ToList();
    try
    {
        var tabela = ComparadorAvaliacao.Tabela(arquivosResumo.Select(AvaliadorManual.LerResumo).ToList());
        var destino = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(arquivosResumo[0]))!, ComparadorAvaliacao.ArquivoComparacao);
        await File.WriteAllTextAsync(destino, tabela, new System.Text.UTF8Encoding(false));
        Console.Write(tabela);
        Console.WriteLine($"Tabela gravada em {destino}");
    }
    catch (InvalidOperationException ex)
    {
        Console.WriteLine($"Comparação não executada: {ex.Message}");
        Environment.ExitCode = 1;
    }
    return;
}

// Verifica se perguntas da avaliação manual aparecem nos datasets (só lê arquivos; não usa o banco)
if (args.Contains("--verificar-avaliacao"))
{
    var arquivoAvaliacao = ValorDe("--verificar-avaliacao");
    var inicioPastas = Array.IndexOf(args, "--datasets");
    var pastasDatasets = inicioPastas < 0 ? new List<string>() : args.Skip(inicioPastas + 1).TakeWhile(a => !a.StartsWith("--")).ToList();
    if (arquivoAvaliacao is null || pastasDatasets.Count == 0)
    {
        Console.WriteLine("Uso: --verificar-avaliacao <avaliacao-manual.csv> --datasets <pasta1> [<pasta2> ...]");
        Environment.ExitCode = 2;
        return;
    }

    try
    {
        var leitura = AvaliacaoManual.Ler(arquivoAvaliacao);
        if (!leitura.Valida)
        {
            foreach (var erro in leitura.Erros) Console.WriteLine($"CSV inválido: {erro}");
            Environment.ExitCode = 2;
            return;
        }

        var doDataset = new List<(string Origem, string Pergunta)>();
        foreach (var pasta in pastasDatasets)
        foreach (var nome in new[] { DatasetExportador.ArquivoTreino, DatasetExportador.ArquivoAvaliacao })
        {
            var arquivo = Path.Combine(pasta, nome);
            if (!File.Exists(arquivo)) throw new InvalidOperationException($"Arquivo não encontrado: '{arquivo}'.");
            doDataset.AddRange(AvaliacaoManual.PerguntasDoJsonl(arquivo).Select(p => (arquivo, p)));
        }

        var coincidencias = AvaliacaoManual.Verificar(leitura.Perguntas, doDataset);
        foreach (var c in coincidencias)
            Console.WriteLine($"{c.Tipo} | manual: {c.PerguntaManual} | dataset: {c.PerguntaDataset} | {c.Origem}" +
                (c.Tipo == AvaliacaoManual.Parecida ? $" | similaridade {c.Similaridade:0.00}" : ""));
        var iguais = coincidencias.Count(c => c.Tipo == AvaliacaoManual.Igual);
        Console.WriteLine($"Verificação: {leitura.Perguntas.Count} perguntas, {iguais} iguais, {coincidencias.Count - iguais} parecidas.");
        Environment.ExitCode = iguais > 0 ? 1 : 0;
    }
    catch (InvalidOperationException ex)
    {
        Console.WriteLine(ex.Message);
        Environment.ExitCode = 2;
    }
    return;
}

if (args.Contains("--seed-chatbot"))
{
    if (!app.Environment.IsDevelopment())
    {
        Console.WriteLine("O seed do chatbot só roda no ambiente Development.");
        return;
    }

    using var escopo = app.Services.CreateScope();
    var resultado = await escopo.ServiceProvider.GetRequiredService<ChatbotSeeder>().ExecutarAsync();
    Console.WriteLine($"Seed do chatbot: {resultado.LivrosCriados} livros, {resultado.ClientesCriados} clientes e {resultado.PedidosCriados} pedidos criados.");
    return;
}

var posicaoDataset = Array.IndexOf(args, "--gerar-dataset");
if (posicaoDataset >= 0)
{
    if (!app.Environment.IsDevelopment())
    {
        Console.WriteLine("A geração do dataset só roda no ambiente Development.");
        return;
    }

    var pasta = ValorDe("--gerar-dataset") ?? Path.Combine(Directory.GetCurrentDirectory(), "dataset-saida");
    var versao = ValorDe("--versao");

    using var escopoDataset = app.Services.CreateScope();
    var datasetService = escopoDataset.ServiceProvider.GetRequiredService<DatasetService>();
    try
    {
        if (versao is null)
        {
            var manifesto = await datasetService.GerarAsync(pasta);
            Console.WriteLine($"Dataset gerado em {pasta}: {manifesto.TotalTreino} exemplos de treino, {manifesto.TotalAvaliacao} de avaliação (hash {manifesto.HashTreino}).");
        }
        else if (versao == DatasetV2.Versao)
        {
            var anterior = ValorDe("--anterior");
            var feedback = ValorDe("--feedback");
            if (anterior is null || feedback is null)
            {
                Console.WriteLine("Informe --anterior <pasta do dataset anterior> e --feedback <feedback-revisao.jsonl revisado>.");
                Environment.ExitCode = 1;
                return;
            }

            var excluirPerguntas = ValorDe("--excluir-perguntas");
            if (args.Contains("--excluir-perguntas") && excluirPerguntas is null)
            {
                Console.WriteLine("Informe o arquivo depois de --excluir-perguntas (ex.: C:\\ia\\avaliacao-manual.csv).");
                Environment.ExitCode = 1;
                return;
            }

            var m = await datasetService.GerarV2Async(pasta, anterior, feedback, excluirPerguntas);
            Console.WriteLine($"Dataset v2: {m.TotalTreino} exemplos ({m.ExemplosHerdados} herdados, {m.ExemplosNovos} novos: " +
                $"{m.NovosPorOrigem.RegeneradosDoBanco} regenerados do banco (vendas e perfil), {m.NovosPorOrigem.GenerosInexistentes} gêneros, " +
                $"{m.NovosPorOrigem.PaginasDificeis} páginas difíceis, {m.NovosPorOrigem.ExploracaoCatalogo} exploração do catálogo, " +
                $"{m.NovosPorOrigem.CriteriosNaoSuportados} critérios não suportados, " +
                $"{m.NovosPorOrigem.Feedback} feedback). Hash {m.HashTreino}.");
            Console.WriteLine($"Feedback: {m.Feedback.Revisados} revisados, {m.Feedback.Aprovados} aprovados, {m.Feedback.NaoAprovados} não aprovados " +
                $"({m.Feedback.AprovadosSemRevisor} sem revisor), {m.Feedback.ExcluidosNaSegundaCamada} excluídos na segunda camada, " +
                $"{m.Feedback.ExcluidosPorAvaliacaoManual} excluídos por estarem na avaliação manual.");
        }
        else
        {
            Console.WriteLine($"Versão '{versao}' não suportada. Use --versao {DatasetV2.Versao} ou omita a opção para o v1.");
            Environment.ExitCode = 1;
        }
    }
    catch (InvalidOperationException ex)
    {
        Console.WriteLine($"Dataset não gerado: {ex.Message}");
        Environment.ExitCode = 1;
    }
    return;
}

if (args.Contains("--seed-vendas-v2"))
{
    if (!app.Environment.IsDevelopment())
    {
        Console.WriteLine("O seed de vendas v2 só roda no ambiente Development.");
        return;
    }

    using var escopoVendas = app.Services.CreateScope();
    var vendas = await escopoVendas.ServiceProvider.GetRequiredService<VendasV2Seeder>().ExecutarAsync(DateTime.UtcNow);
    Console.WriteLine($"Seed de vendas v2: {vendas.Pedidos} pedidos para {vendas.Clientes} clientes");
    return;
}

if (args.Contains("--seed-feedback"))
{
    if (!app.Environment.IsDevelopment())
    {
        Console.WriteLine("O seed de feedback só roda no ambiente Development.");
        return;
    }

    using var escopoSeedFeedback = app.Services.CreateScope();
    var seedFeedback = await escopoSeedFeedback.ServiceProvider.GetRequiredService<FeedbackSeeder>().ExecutarAsync(DateTime.UtcNow);
    Console.WriteLine($"Seed de feedback: {seedFeedback.Mensagens} mensagens, {seedFeedback.Avaliacoes} avaliações ({seedFeedback.Uteis} úteis, {seedFeedback.NaoUteis} não úteis)");
    return;
}

var posicaoFeedback = Array.IndexOf(args, "--exportar-feedback");
if (posicaoFeedback >= 0)
{
    if (!app.Environment.IsDevelopment())
    {
        Console.WriteLine("A exportação de feedback só roda no ambiente Development.");
        return;
    }

    var pastaFeedback = posicaoFeedback + 1 < args.Length
        ? args[posicaoFeedback + 1]
        : Path.Combine(Directory.GetCurrentDirectory(), "feedback-saida");

    using var escopoFeedback = app.Services.CreateScope();
    var resumo = await escopoFeedback.ServiceProvider.GetRequiredService<FeedbackService>().ExportarAsync(pastaFeedback);
    Console.WriteLine($"Feedback exportado em {pastaFeedback}: {resumo.TotalAvaliacoes} avaliações ({resumo.Uteis} úteis, {resumo.NaoUteis} não úteis), {resumo.Elegiveis} elegíveis para revisão.");
    Console.WriteLine("Exclusões: " + string.Join(", ", resumo.Exclusoes.Select(e => $"{e.Key} = {e.Value}")));
    return;
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors("PermitirFrontend");

app.MapControllers();

app.UseHttpsRedirection();

var summaries = new[]
{
    "Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
};

app.MapGet("/weatherforecast", () =>
{
    var forecast =  Enumerable.Range(1, 5).Select(index =>
        new WeatherForecast
        (
            DateOnly.FromDateTime(DateTime.Now.AddDays(index)),
            Random.Shared.Next(-20, 55),
            summaries[Random.Shared.Next(summaries.Length)]
        ))
        .ToArray();
    return forecast;
})
.WithName("GetWeatherForecast");

app.Run();

record WeatherForecast(DateOnly Date, int TemperatureC, string? Summary)
{
    public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);
}
