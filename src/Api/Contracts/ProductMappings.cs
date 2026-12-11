using Core.Domain;
using Core.Reports;

namespace Api.Contracts;

public static class ProductMappings
{
    public static ProductDto ToContract(this Product p) =>
        new(p.Id, p.Sku, p.Name, p.Unit, p.Quantity);

    public static LowStockDto ToContract(this StockLine line) =>
        new(line.Sku, line.Name, line.Quantity, line.Unit);
}
