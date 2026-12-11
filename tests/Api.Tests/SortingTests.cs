using System.Net;
using System.Net.Http.Json;
using Api.Contracts;

namespace Api.Tests;

public sealed class SortingTests(ApiFactory factory)
    : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private async Task<string> SeedAsync(params (string Suffix, int Quantity)[] rows)
    {
        var tag = Guid.NewGuid().ToString("N")[..8];

        for (var i = 0; i < rows.Length; i++)
        {
            await _client.PostAsJsonAsync("/api/v1/products", new
            {
                sku = $"{tag}-{i}",
                name = $"Item {tag} {rows[i].Suffix}",
                unit = "pcs",
                quantity = rows[i].Quantity
            });
        }

        return tag;
    }

    [Fact]
    public async Task List_sorts_by_quantity_descending()
    {
        var tag = await SeedAsync(("A", 20), ("B", 30), ("C", 10));

        var page = await _client.GetFromJsonAsync<PagedResult<ProductDto>>(
            $"/api/v1/products?search={tag}&sort=quantity&desc=true");

        Assert.NotNull(page);
        Assert.Equal([30, 20, 10], page.Items.Select(p => p.Quantity).ToArray());
    }

    [Fact]
    public async Task List_sorts_by_name_ascending()
    {
        var tag = await SeedAsync(("B", 1), ("C", 2), ("A", 3));

        var page = await _client.GetFromJsonAsync<PagedResult<ProductDto>>(
            $"/api/v1/products?search={tag}&sort=name");

        Assert.NotNull(page);
        Assert.Equal([$"Item {tag} A", $"Item {tag} B", $"Item {tag} C"],
            page.Items.Select(p => p.Name).ToArray());
    }

    [Fact]
    public async Task List_with_unknown_sort_field_returns_400()
    {
        var response = await _client.GetAsync("/api/v1/products?sort=color");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
