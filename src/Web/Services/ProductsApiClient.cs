using System.Net;
using System.Net.Http.Json;
using Api.Contracts;
using Web.Contracts;

namespace Web.Services;

public sealed class ProductsApiClient(HttpClient http)
{
    private const string Unavailable = "Api недоступний. Перевірте, чи запущено src/Api.";
    private const string AlreadyGone = "Запис не знайдено — можливо, його вже видалили.";

    public static string Describe(HttpRequestException ex) =>
        ex.StatusCode is null ? Unavailable : $"Сервер повернув {(int)ex.StatusCode}.";

    public async Task<PagedResult<ProductDto>> ListAsync(
        string? search = null, string sort = "sku", bool desc = false, CancellationToken ct = default)
    {
        var url = $"api/products?pageSize=100&sort={Uri.EscapeDataString(sort)}&desc={(desc ? "true" : "false")}";

        if (!string.IsNullOrWhiteSpace(search))
            url += $"&search={Uri.EscapeDataString(search.Trim())}";

        return await http.GetFromJsonAsync<PagedResult<ProductDto>>(url, ct)
            ?? new PagedResult<ProductDto>([], 0);
    }

    public async Task<ProductDto?> FindAsync(string id, CancellationToken ct = default)
    {
        using var response = await http.GetAsync($"api/products/{Uri.EscapeDataString(id)}", ct);

        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ProductDto>(ct);
    }

    public Task<ApiResult> CreateAsync(ProductModel m) =>
        SendAsync(HttpMethod.Post, "api/products", m);

    public Task<ApiResult> UpdateAsync(ProductModel m) =>
        SendAsync(HttpMethod.Put, $"api/products/{Uri.EscapeDataString(m.Id)}", m);

    public async Task<ApiResult> DeleteAsync(string id, CancellationToken ct = default)
    {
        try
        {
            using var response = await http.DeleteAsync($"api/products/{Uri.EscapeDataString(id)}", ct);

            if (response.IsSuccessStatusCode)
                return new ApiResult(true);

            if (response.StatusCode == HttpStatusCode.NotFound)
                return new ApiResult(false, AlreadyGone);

            return new ApiResult(false, $"Сервер повернув {(int)response.StatusCode}.");
        }
        catch (HttpRequestException)
        {
            return new ApiResult(false, Unavailable);
        }
    }

    private async Task<ApiResult> SendAsync(HttpMethod method, string url, ProductModel model)
    {
        try
        {
            using var request = new HttpRequestMessage(method, url)
            {
                Content = JsonContent.Create(model.ToRequest())
            };
            using var response = await http.SendAsync(request);

            if (response.IsSuccessStatusCode)
                return new ApiResult(true);

            if (response.StatusCode == HttpStatusCode.NotFound)
                return new ApiResult(false, AlreadyGone);

            if (response.StatusCode == HttpStatusCode.BadRequest)
            {
                var problem = await response.Content.ReadFromJsonAsync<ValidationProblemResponse>();
                return new ApiResult(false, "Дані не пройшли перевірку.", problem?.Errors);
            }

            if (response.StatusCode == HttpStatusCode.Conflict)
            {
                var problem = await response.Content.ReadFromJsonAsync<ProblemResponse>();
                return new ApiResult(false, problem?.Detail ?? "Конфлікт даних.");
            }

            return new ApiResult(false, $"Сервер повернув {(int)response.StatusCode}.");
        }
        catch (HttpRequestException)
        {
            return new ApiResult(false, Unavailable);
        }
    }
}