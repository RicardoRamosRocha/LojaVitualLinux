using LojaVirtual.Models;
using Xunit;

namespace LojaVirtual.Tests;

public sealed class OnDemandCommerceTests
{
    [Fact]
    public void Product_calculates_supplier_cost_and_gross_margin_from_reference_price()
    {
        var product = new Product
        {
            SupplierReferencePrice = 100m,
            Price = 150m,
            IsAvailable = true
        };

        Assert.Equal(70m, product.CalculatedCommercialCost);
        Assert.Equal(80m, product.GrossMargin);
        Assert.Equal(53.33m, product.GrossMarginPercentage);
    }

    [Fact]
    public void Product_keeps_barcode_as_text_and_defaults_to_available()
    {
        var product = new Product { Barcode = "0001234567890" };

        Assert.Equal("0001234567890", product.Barcode);
        Assert.True(product.IsAvailable);
    }

    [Fact]
    public void New_order_item_can_snapshot_commercial_cost_without_changing_unit_price()
    {
        var product = new Product { SupplierReferencePrice = 40m, Price = 80m };
        var item = new OrderItem
        {
            Product = product,
            UnitPrice = product.Price,
            CommercialCost = product.CalculatedCommercialCost,
            Quantity = 3
        };

        Assert.Equal(80m, item.UnitPrice);
        Assert.Equal(28m, item.CommercialCost);
        Assert.Equal(84m, item.CommercialCost * item.Quantity);
    }
}
