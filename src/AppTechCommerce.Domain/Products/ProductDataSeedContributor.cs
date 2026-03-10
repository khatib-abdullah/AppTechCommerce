using System.Threading.Tasks;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;

namespace AppTechCommerce.Products;

public class ProductDataSeedContributor : IDataSeedContributor, ITransientDependency
{
    private readonly ProductManager _productManager;
    private readonly IProductRepository _productRepository;

    public ProductDataSeedContributor(
        ProductManager productManager,
        IProductRepository productRepository)
    {
        _productManager = productManager;
        _productRepository = productRepository;
    }

    public async Task SeedAsync(DataSeedContext context)
    {
        if (await _productRepository.GetCountAsync() > 0)
            return;

        var products = new[]
        {
            ("Wireless Mouse",         "Ergonomic wireless mouse with 2.4 GHz connectivity",  29.99m,  150, "WM-001"),
            ("Mechanical Keyboard",    "Tenkeyless mechanical keyboard with blue switches",    89.99m,   75, "MK-001"),
            ("27\" Monitor",           "27-inch 4K IPS monitor with HDR support",             349.99m,  40, "MN-001"),
            ("USB-C Hub",              "7-in-1 USB-C hub with HDMI, USB 3.0, and SD card",    49.99m,  200, "UH-001"),
            ("Laptop Stand",           "Adjustable aluminium laptop stand",                    39.99m,  120, "LS-001"),
            ("Webcam HD",              "1080p HD webcam with built-in microphone",             69.99m,   90, "WC-001"),
            ("Noise-Cancelling Headphones", "Over-ear ANC headphones with 30h battery",       129.99m,  60, "HP-001"),
            ("SSD 1TB",                "M.2 NVMe SSD with 3500 MB/s read speed",              109.99m,  85, "SD-001"),
            ("RAM 16GB DDR5",          "16 GB DDR5 4800 MHz desktop memory module",            64.99m,  110, "RM-001"),
            ("Graphics Card RTX 4060", "NVIDIA GeForce RTX 4060 8 GB GDDR6",                 399.99m,  25, "GC-001"),
        };

        foreach (var (name, description, price, stock, sku) in products)
        {
            var product = await _productManager.CreateAsync(name, price, stock, sku, description);
            await _productRepository.InsertAsync(product);
        }
    }
}
