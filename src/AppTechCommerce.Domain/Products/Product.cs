using System;
using Volo.Abp.Domain.Entities.Auditing;

namespace AppTechCommerce.Products;

public class Product : FullAuditedAggregateRoot<Guid>
{
    public virtual string Name { get; private set; } = null!;
    public virtual string? Description { get; private set; }
    public virtual decimal Price { get; private set; }
    public virtual int StockQuantity { get; private set; }
    public virtual string Sku { get; private set; } = null!;

    private Product() { }

    internal Product(
        Guid id,
        string name,
        decimal price,
        int stockQuantity,
        string sku,
        string? description = null)
        : base(id)
    {
        SetName(name);
        SetPrice(price);
        SetStockQuantity(stockQuantity);
        SetSku(sku);
        SetDescription(description);
    }

    internal virtual void SetName(string name)
    {
        var error = ProductValidator.ValidateName(name);
        if (error is not null) throw error.ToBusinessException();
        Name = name;
    }

    internal virtual void SetDescription(string? description)
    {
        var error = ProductValidator.ValidateDescription(description);
        if (error is not null) throw error.ToBusinessException();
        Description = description;
    }

    internal virtual void SetPrice(decimal price)
    {
        var error = ProductValidator.ValidatePrice(price);
        if (error is not null) throw error.ToBusinessException();
        Price = price;
    }

    internal virtual void SetStockQuantity(int stockQuantity)
    {
        var error = ProductValidator.ValidateStockQuantity(stockQuantity);
        if (error is not null) throw error.ToBusinessException();
        StockQuantity = stockQuantity;
    }

    internal virtual void SetSku(string sku)
    {
        var error = ProductValidator.ValidateSku(sku);
        if (error is not null) throw error.ToBusinessException();
        Sku = sku;
    }
}
