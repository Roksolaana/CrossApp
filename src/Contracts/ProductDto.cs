namespace Api.Contracts;

public sealed record ProductDto(string Id, string Sku, string Name, string Unit, int Quantity);

public sealed record LowStockDto(string Sku, string Name, int Quantity, string Unit);
