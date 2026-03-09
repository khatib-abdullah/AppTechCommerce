using System;
using Volo.Abp;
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
        Name = Check.NotNullOrWhiteSpace(name, nameof(name), ProductConsts.MaxNameLength);
    }

    internal virtual void SetDescription(string? description)
    {
        if (description is not null)
        {
            Check.Length(description, nameof(description), ProductConsts.MaxDescriptionLength);
        }
        Description = description;
    }

    internal virtual void SetPrice(decimal price)
    {
        Price = Check.Range(price, nameof(price), ProductConsts.MinPrice, decimal.MaxValue);
    }

    internal virtual void SetStockQuantity(int stockQuantity)
    {
        StockQuantity = Check.Range(stockQuantity, nameof(stockQuantity), 0, int.MaxValue);
    }

    internal virtual void SetSku(string sku)
    {
        Sku = Check.NotNullOrWhiteSpace(sku, nameof(sku), ProductConsts.MaxSkuLength);
    }
}
