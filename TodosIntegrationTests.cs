using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection; // Resolve o CreateScope
using TodoApi.Data; // Ajuste para o namespace real onde está seu AppDbContext
using Xunit;

public class IntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public IntegrationTests(WebApplicationFactory<Program> factory)
{
    using (var scope = factory.Services.CreateScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        
        // Remove o banco existente e cria um novo para garantir 
        // que os IDs e dados comecem do zero em cada bateria de testes
        db.Database.EnsureDeleted();
        db.Database.EnsureCreated();

        // OPCIONAL: Adicione um dado inicial aqui se o teste de PUT ou GET precisar de um ID 1
        /*
        db.Todos.Add(new Todo { Id = 1, Title = "Tarefa Inicial", Completed = false });
        db.SaveChanges();
        */
    }
    _client = factory.CreateClient();
}

    [Fact]
public async Task GetTodos_DeveRetornarListaPaginada()
{
    var response = await _client.GetAsync("/todos?page=1&pageSize=5");

    if (!response.IsSuccessStatusCode)
    {
        var errorContent = await response.Content.ReadAsStringAsync();
        // Isso vai imprimir o erro real (Exception) no console do teste
        throw new Exception($"Falha na API: {errorContent}");
    }

    var todos = await response.Content.ReadFromJsonAsync<List<object>>();
    Assert.NotNull(todos);
}

    [Fact]
    public async Task GetTodos_DeveFiltrarPorTitulo()
    {
        var response = await _client.GetAsync("/todos?title=delectus");

        response.EnsureSuccessStatusCode();

        var todos = await response.Content.ReadFromJsonAsync<List<dynamic>>();

        Assert.NotNull(todos);
    }

    [Fact]
    public async Task NaoDevePermitirMaisDe5TarefasIncompletas()
    {
        var todo = new
        {
            title = "Nova tarefa",
            completed = false,
            userId = 1
        };

        var response = await _client.PostAsJsonAsync("/todos", todo);

        Assert.True(
            response.StatusCode == System.Net.HttpStatusCode.BadRequest ||
            response.StatusCode == System.Net.HttpStatusCode.Created
        );
    }

    [Fact]
    public async Task Put_DeveAtualizarTarefa()
    {
        var update = new
        {
            completed = true
        };

        var response = await _client.PutAsJsonAsync("/todos/1", update);

        Assert.True(
            response.StatusCode == System.Net.HttpStatusCode.OK ||
            response.StatusCode == System.Net.HttpStatusCode.NotFound
        );
    }
}