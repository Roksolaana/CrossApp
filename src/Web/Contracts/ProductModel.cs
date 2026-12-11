using System.ComponentModel.DataAnnotations;
using Api.Contracts;

namespace Web.Contracts;

public sealed class ProductModel
{
    public string Id { get; set; } = "";

    [Required(ErrorMessage = "Артикул обов'язковий.")]
    public string Sku { get; set; } = "";

    [Required(ErrorMessage = "Назва обов'язкова.")]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = "Одиниця виміру обов'язкова.")]
    public string Unit { get; set; } = "";

    [Range(0, int.MaxValue, ErrorMessage = "Кількість не може бути від'ємною.")]
    public int Quantity { get; set; }

    public static ProductModel From(ProductDto dto) => new()
    {
        Id = dto.Id,
        Sku = dto.Sku,
        Name = dto.Name,
        Unit = dto.Unit,
        Quantity = dto.Quantity
    };

    public SaveProductRequest ToRequest() => new(Sku, Name, Unit, Quantity);
}

public sealed record ApiResult(
    bool Ok,
    string? Message = null,
    Dictionary<string, string[]>? Errors = null);

public sealed record ValidationProblemResponse(string? Title, Dictionary<string, string[]>? Errors);

public sealed record ProblemResponse(string? Title, string? Detail);
