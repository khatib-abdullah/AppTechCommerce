using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using AppTechCommerce.Products;
using Shouldly;
using Volo.Abp.Caching;
using Volo.Abp.Modularity;
using Xunit;

namespace AppTechCommerce.ProductImports;

public abstract class ProductImportProcessor_Tests<TStartupModule> : AppTechCommerceApplicationTestBase<TStartupModule>
    where TStartupModule : IAbpModule
{
    private readonly ProductImportProcessor _processor;
    private readonly IProductRepository _productRepository;
    private readonly ProductManager _productManager;
    private readonly IProductImportErrorRepository _errorRepository;
    private readonly IDistributedCache<ProductSkuCacheItem> _skuCache;

    protected ProductImportProcessor_Tests()
    {
        _processor         = GetRequiredService<ProductImportProcessor>();
        _productRepository = GetRequiredService<IProductRepository>();
        _productManager    = GetRequiredService<ProductManager>();
        _errorRepository   = GetRequiredService<IProductImportErrorRepository>();
        _skuCache          = GetRequiredService<IDistributedCache<ProductSkuCacheItem>>();
    }

    private static Stream Csv(string content) =>
        new MemoryStream(Encoding.UTF8.GetBytes(content));

    [Fact]
    public async Task ProcessAsync_Should_Import_All_Valid_Rows()
    {
        var csv = "Name,SKU,Price,Stock\nLaptop,PROC-LAP-001,999.99,10\nMouse,PROC-MOU-001,29.99,100";
        var jobId = Guid.NewGuid();

        var result = await _processor.ProcessAsync(Csv(csv), jobId);

        result.TotalLines.ShouldBe(2);
        result.SuccessCount.ShouldBe(2);
        result.FailureCount.ShouldBe(0);

        (await _productRepository.FindAsync(p => p.Sku == "PROC-LAP-001")).ShouldNotBeNull();
        (await _productRepository.FindAsync(p => p.Sku == "PROC-MOU-001")).ShouldNotBeNull();
    }

    [Fact]
    public async Task ProcessAsync_Should_Skip_Header_And_Count_Data_Rows_Only()
    {
        var csv = "Name,SKU,Price,Stock\nKeyboard,PROC-KEY-001,79.99,30";
        var jobId = Guid.NewGuid();

        var result = await _processor.ProcessAsync(Csv(csv), jobId);

        result.TotalLines.ShouldBe(1);
    }

    [Fact]
    public async Task ProcessAsync_Should_Return_Zero_For_Header_Only_File()
    {
        var csv = "Name,SKU,Price,Stock\n";
        var jobId = Guid.NewGuid();

        var result = await _processor.ProcessAsync(Csv(csv), jobId);

        result.TotalLines.ShouldBe(0);
        result.SuccessCount.ShouldBe(0);
        result.FailureCount.ShouldBe(0);
    }

    [Fact]
    public async Task ProcessAsync_Should_Record_Error_For_Insufficient_Columns()
    {
        var csv = "Name,SKU,Price,Stock\nOnlyOneColumn";
        var jobId = Guid.NewGuid();

        var result = await _processor.ProcessAsync(Csv(csv), jobId);

        result.TotalLines.ShouldBe(1);
        result.SuccessCount.ShouldBe(0);
        result.FailureCount.ShouldBe(1);

        var errors = await _errorRepository.GetByJobIdAsync(jobId);
        errors.Count.ShouldBe(1);
        errors[0].ErrorMessage.ShouldContain("Insufficient");
        errors[0].LineNumber.ShouldBe(2);
    }

    [Fact]
    public async Task ProcessAsync_Should_Record_Error_For_Invalid_Price()
    {
        var csv = "Name,SKU,Price,Stock\nWidget,PROC-WID-001,not-a-price,5";
        var jobId = Guid.NewGuid();

        var result = await _processor.ProcessAsync(Csv(csv), jobId);

        result.FailureCount.ShouldBe(1);
        result.SuccessCount.ShouldBe(0);

        var errors = await _errorRepository.GetByJobIdAsync(jobId);
        errors.Count.ShouldBe(1);
        errors[0].ErrorMessage.ShouldContain("Invalid numeric");
    }

    [Fact]
    public async Task ProcessAsync_Should_Record_Error_For_Invalid_Stock()
    {
        var csv = "Name,SKU,Price,Stock\nWidget,PROC-WID-002,10.00,not-a-number";
        var jobId = Guid.NewGuid();

        var result = await _processor.ProcessAsync(Csv(csv), jobId);

        result.FailureCount.ShouldBe(1);
    }

    [Fact]
    public async Task ProcessAsync_Should_Record_Error_For_Validation_Failure()
    {
        // price below minimum
        var csv = "Name,SKU,Price,Stock\nItem,PROC-ITEM-001,0.00,5";
        var jobId = Guid.NewGuid();

        var result = await _processor.ProcessAsync(Csv(csv), jobId);

        result.FailureCount.ShouldBe(1);
        result.SuccessCount.ShouldBe(0);

        var errors = await _errorRepository.GetByJobIdAsync(jobId);
        errors.Count.ShouldBe(1);
    }

    [Fact]
    public async Task ProcessAsync_Should_Partially_Succeed_With_Mixed_Rows()
    {
        var csv = string.Join("\n",
            "Name,SKU,Price,Stock",
            "ValidProduct,PROC-MIX-001,49.99,10",
            ",PROC-MIX-002,10.00,5",          // empty name → validation error
            "AnotherValid,PROC-MIX-003,19.99,20"
        );
        var jobId = Guid.NewGuid();

        var result = await _processor.ProcessAsync(Csv(csv), jobId);

        result.TotalLines.ShouldBe(3);
        result.SuccessCount.ShouldBe(2);
        result.FailureCount.ShouldBe(1);

        (await _productRepository.FindAsync(p => p.Sku == "PROC-MIX-001")).ShouldNotBeNull();
        (await _productRepository.FindAsync(p => p.Sku == "PROC-MIX-003")).ShouldNotBeNull();
    }

    [Fact]
    public async Task ProcessAsync_Should_Record_Errors_Per_JobId()
    {
        var csv = "Name,SKU,Price,Stock\nBad";
        var jobId1 = Guid.NewGuid();
        var jobId2 = Guid.NewGuid();

        await _processor.ProcessAsync(Csv(csv), jobId1);
        await _processor.ProcessAsync(Csv(csv), jobId2);

        var errors1 = await _errorRepository.GetListAsync(e => e.JobId == jobId1);
        var errors2 = await _errorRepository.GetListAsync(e => e.JobId == jobId2);

        errors1.Count.ShouldBe(1);
        errors2.Count.ShouldBe(1);
    }

    [Fact]
    public async Task ProcessAsync_Should_Accept_Optional_Description_Column()
    {
        var csv = "Name,SKU,Price,Stock,Description\nMonitor,PROC-MON-001,399.99,5,A great monitor";
        var jobId = Guid.NewGuid();

        var result = await _processor.ProcessAsync(Csv(csv), jobId);

        result.SuccessCount.ShouldBe(1);
        result.FailureCount.ShouldBe(0);

        var product = await _productRepository.FindAsync(p => p.Sku == "PROC-MON-001");
        product.ShouldNotBeNull();
        product.Description.ShouldBe("A great monitor");
    }

    // ── Duplicate SKU ─────────────────────────────────────────────────────────

    [Fact]
    public async Task ProcessAsync_Should_Record_Error_For_Duplicate_Sku_Within_File()
    {
        // Two rows share the same SKU — first succeeds, second is a duplicate
        var csv = "Name,SKU,Price,Stock\nProduct A,PROC-DUP-001,10.00,5\nProduct B,PROC-DUP-001,20.00,10";
        var jobId = Guid.NewGuid();

        var result = await _processor.ProcessAsync(Csv(csv), jobId);

        result.TotalLines.ShouldBe(2);
        result.SuccessCount.ShouldBe(1);
        result.FailureCount.ShouldBe(1);

        var errors = await _errorRepository.GetByJobIdAsync(jobId);
        errors.Count.ShouldBe(1);
        errors[0].LineNumber.ShouldBe(3); // header = line 1, first row = line 2, duplicate = line 3
        errors[0].ErrorMessage.ShouldContain("Duplicate SKU in file");
    }

    [Fact]
    public async Task ProcessAsync_Should_Record_Error_For_Sku_Already_In_Database()
    {
        // Insert a product directly so its SKU is in the DB
        await WithUnitOfWorkAsync(async () =>
        {
            var existing = await _productManager.CreateAsync("Existing Product", 10m, 5, "PROC-DBDUP-001");
            await _productRepository.InsertAsync(existing);
        });

        // Remove any cached SKU list so the processor fetches fresh data from the DB
        await _skuCache.RemoveAsync(ProductSkuCacheItem.CacheKey);

        var csv = "Name,SKU,Price,Stock\nNew Product,PROC-DBDUP-001,15.00,8";
        var jobId = Guid.NewGuid();

        var result = await _processor.ProcessAsync(Csv(csv), jobId);

        result.TotalLines.ShouldBe(1);
        result.SuccessCount.ShouldBe(0);
        result.FailureCount.ShouldBe(1);

        var errors = await _errorRepository.GetByJobIdAsync(jobId);
        errors.Count.ShouldBe(1);
        errors[0].ErrorMessage.ShouldContain("already exists");
    }
}
