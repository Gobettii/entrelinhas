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

var app = builder.Build();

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

    var pasta = posicaoDataset + 1 < args.Length
        ? args[posicaoDataset + 1]
        : Path.Combine(Directory.GetCurrentDirectory(), "dataset-saida");

    using var escopoDataset = app.Services.CreateScope();
    var manifesto = await escopoDataset.ServiceProvider.GetRequiredService<DatasetService>().GerarAsync(pasta);
    Console.WriteLine($"Dataset gerado em {pasta}: {manifesto.TotalTreino} exemplos de treino, {manifesto.TotalAvaliacao} de avaliação (hash {manifesto.HashTreino}).");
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
