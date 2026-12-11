using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace Api.Tests;

public sealed class ProblemDetailsTests(ApiFactory factory)
    : IClassFixture<ApiFactory>
{
    private const string ProblemJson = "application/problem+json";

    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Invalid_body_returns_400_problem_details_with_errors()
    {
        var response = await _client.PostAsJsonAsync("/api/v1/products",
            new { sku = "", name = "", unit = "", quantity = -1 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(ProblemJson, response.Content.Headers.ContentType?.MediaType);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(400, body.GetProperty("status").GetInt32());
        Assert.True(body.TryGetProperty("title", out _));
        Assert.True(body.TryGetProperty("errors", out _));
    }

    [Fact]
    public async Task Malformed_json_returns_400_problem_details()
    {
        using var content = new StringContent("{ not json", Encoding.UTF8, "application/json");

        var response = await _client.PostAsync("/api/v1/products", content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(ProblemJson, response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Unknown_id_returns_404_problem_details()
    {
        var response = await _client.GetAsync("/api/v1/products/no-such-id");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(ProblemJson, response.Content.Headers.ContentType?.MediaType);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(404, body.GetProperty("status").GetInt32());
        Assert.Equal("Товар не знайдено", body.GetProperty("title").GetString());
        Assert.Equal("Id no-such-id", body.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task Delete_unknown_id_returns_404_problem_details()
    {
        var response = await _client.DeleteAsync("/api/v1/products/no-such-id");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(ProblemJson, response.Content.Headers.ContentType?.MediaType);
    }
}
