using System.Collections.Generic;

namespace AppTechCommerce.Products;

public class ProductSkuCacheItem
{
    internal const string CacheKey = "all";

    public List<string> Skus { get; set; } = [];
}
