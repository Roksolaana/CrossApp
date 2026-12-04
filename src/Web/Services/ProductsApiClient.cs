using System.Net;
using System.Net.Http.Json;
using Web.Contracts;

namespace Web.Services;

public sealed class ProductsApiClient(HttpClient http)
{
    public static string Describe(HttpRequestException ex) =>
        ex.StatusCode is null
            ? "Api недоступний. Перевірте, чи запущено src/Api."
            : $"Сервер повернув {(int)ex.StatusCode}.";

    public async Task<PagedResponse<ProductModel>> ListAsync(CancellationToken ct = default) =>
        await http.GetFromJsonAsync<PagedResponse<ProductModel>>("api/products?pageSize=100", ct)
        ?? new PagedResponse<ProductModel>([], 0);

    public async Task<ProductModel?> FindAsync(string id, CancellationToken ct = default)
    {
        using var response = await http.GetAsync($"api/products/{Uri.EscapeDataString(id)}", ct);

        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ProductModel>(ct);
    }

    public Task<ApiResult> CreateAsync(ProductModel m, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Post, "api/products", m, ct);

    public Task<ApiResult> UpdateAsync(ProductModel m, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Put, $"api/products/{Uri.EscapeDataString(m.Id)}", m, ct);

    private async Task<ApiResult> SendAsync(
        HttpMethod method, string url, ProductModel model, CancellationToken ct)
    {
        try
        {
            var body = new { sku = model.Sku, name = model.Name, unit = model.Unit, quantity = model.Quantity };
            using var request = new HttpRequestMessage(method, url) { Content = JsonContent.Create(body) };
            using var response = await http.SendAsync(request, ct);

            if (response.IsSuccessStatusCode)
                return new ApiResult(true);

            if (response.StatusCode == HttpStatusCode.NotFound)
                return new ApiResult(false, "Запис не знайдено — можливо, його вже видалили.");

            if (response.StatusCode == HttpStatusCode.BadRequest)
            {
                var problem = await response.Content.ReadFromJsonAsync<ValidationProblemResponse>(ct);
                return new ApiResult(false, "Дані не пройшли перевірку.", problem?.Errors);
            }

            if (response.StatusCode == HttpStatusCode.Conflict)
            {
                var problem = await response.Content.ReadFromJsonAsync<ProblemResponse>(ct);
                return new ApiResult(false, problem?.Detail ?? "Конфлікт даних.");
            }

            return new ApiResult(false, $"Сервер повернув {(int)response.StatusCode}.");
        }
        catch (HttpRequestException)
        {
            return new ApiResult(false, "Api недоступний. Перевірте, чи запущено src/Api.");
        }
    }
}