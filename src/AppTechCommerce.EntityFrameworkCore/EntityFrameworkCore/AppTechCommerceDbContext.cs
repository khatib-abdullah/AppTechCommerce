using AppTechCommerce.Orders;
using AppTechCommerce.ProductImports;
using AppTechCommerce.Products;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.AuditLogging.EntityFrameworkCore;
using Volo.Abp.BackgroundJobs.EntityFrameworkCore;
using Volo.Abp.BlobStoring.Database.EntityFrameworkCore;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.Modeling;
using Volo.Abp.FeatureManagement.EntityFrameworkCore;
using Volo.Abp.Identity;
using Volo.Abp.Identity.EntityFrameworkCore;
using Volo.Abp.PermissionManagement.EntityFrameworkCore;
using Volo.Abp.SettingManagement.EntityFrameworkCore;
using Volo.Abp.OpenIddict.EntityFrameworkCore;
using Volo.Abp.TenantManagement;
using Volo.Abp.TenantManagement.EntityFrameworkCore;

namespace AppTechCommerce.EntityFrameworkCore;

[ReplaceDbContext(typeof(IIdentityDbContext))]
[ReplaceDbContext(typeof(ITenantManagementDbContext))]
[ConnectionStringName("Default")]
public class AppTechCommerceDbContext :
    AbpDbContext<AppTechCommerceDbContext>,
    ITenantManagementDbContext,
    IIdentityDbContext
{
    public DbSet<Product> Products { get; set; }
    public DbSet<ProductImportJob> ProductImportJobs { get; set; }
    public DbSet<ProductImportError> ProductImportErrors { get; set; }
    public DbSet<Order> Orders { get; set; }
    public DbSet<OrderItem> OrderItems { get; set; }
    public DbSet<OrderStatusHistory> OrderStatusHistories { get; set; }


    #region Entities from the modules

    /* Notice: We only implemented IIdentityProDbContext and ISaasDbContext
     * and replaced them for this DbContext. This allows you to perform JOIN
     * queries for the entities of these modules over the repositories easily. You
     * typically don't need that for other modules. But, if you need, you can
     * implement the DbContext interface of the needed module and use ReplaceDbContext
     * attribute just like IIdentityProDbContext and ISaasDbContext.
     *
     * More info: Replacing a DbContext of a module ensures that the related module
     * uses this DbContext on runtime. Otherwise, it will use its own DbContext class.
     */

    // Identity
    public DbSet<IdentityUser> Users { get; set; }
    public DbSet<IdentityRole> Roles { get; set; }
    public DbSet<IdentityClaimType> ClaimTypes { get; set; }
    public DbSet<OrganizationUnit> OrganizationUnits { get; set; }
    public DbSet<IdentitySecurityLog> SecurityLogs { get; set; }
    public DbSet<IdentityLinkUser> LinkUsers { get; set; }
    public DbSet<IdentityUserDelegation> UserDelegations { get; set; }
    public DbSet<IdentitySession> Sessions { get; set; }

    // Tenant Management
    public DbSet<Tenant> Tenants { get; set; }
    public DbSet<TenantConnectionString> TenantConnectionStrings { get; set; }

    #endregion

    public AppTechCommerceDbContext(DbContextOptions<AppTechCommerceDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        /* Include modules to your migration db context */

        builder.ConfigurePermissionManagement();
        builder.ConfigureSettingManagement();
        builder.ConfigureBackgroundJobs();
        builder.ConfigureAuditLogging();
        builder.ConfigureFeatureManagement();
        builder.ConfigureIdentity();
        builder.ConfigureOpenIddict();
        builder.ConfigureTenantManagement();
        builder.ConfigureBlobStoring();
        
        /* Configure your own tables/entities inside here */

        builder.Entity<Product>(b =>
        {
            b.ToTable(AppTechCommerceConsts.DbTablePrefix + "Products", AppTechCommerceConsts.DbSchema, t =>
            {
                t.HasCheckConstraint("CK_AppProducts_StockQuantity_NonNegative", "\"StockQuantity\" >= 0");
                t.HasCheckConstraint("CK_AppProducts_Price_NonNegative", "\"Price\" >= 0");
            });
            b.ConfigureByConvention();
            b.Property(p => p.Name).IsRequired().HasMaxLength(ProductConsts.MaxNameLength);
            b.Property(p => p.Description).HasMaxLength(ProductConsts.MaxDescriptionLength);
            b.Property(p => p.Price).HasColumnType("numeric(18,2)");
            b.Property(p => p.Sku).IsRequired().HasMaxLength(ProductConsts.MaxSkuLength);
            b.HasIndex(p => p.Sku).IsUnique();
        });

        builder.Entity<ProductImportJob>(b =>
        {
            b.ToTable(AppTechCommerceConsts.DbTablePrefix + "ProductImportJobs", AppTechCommerceConsts.DbSchema);
            b.ConfigureByConvention();
            b.Property(j => j.FileName).IsRequired().HasMaxLength(512);
            b.Property(j => j.BlobName).HasMaxLength(256);
            b.Property(j => j.UserId).HasMaxLength(128);
            b.HasIndex(j => j.Status);
        });

        builder.Entity<ProductImportError>(b =>
        {
            b.ToTable(AppTechCommerceConsts.DbTablePrefix + "ProductImportErrors", AppTechCommerceConsts.DbSchema);
            b.ConfigureByConvention();
            b.Property(e => e.RawLine).HasMaxLength(2048);
            b.Property(e => e.ErrorMessage).IsRequired().HasMaxLength(1024);
            b.HasIndex(e => e.JobId);
        });

        builder.Entity<Order>(b =>
        {
            b.ToTable(AppTechCommerceConsts.DbTablePrefix + "Orders", AppTechCommerceConsts.DbSchema);
            b.ConfigureByConvention();
            b.Property(o => o.Status).IsRequired();
            b.HasMany(o => o.Items).WithOne().HasForeignKey(i => i.OrderId).IsRequired();
            b.Navigation(o => o.Items).HasField("_items").UsePropertyAccessMode(PropertyAccessMode.Field);
            b.HasMany(o => o.StatusHistory).WithOne().HasForeignKey(h => h.OrderId).IsRequired();
            b.Navigation(o => o.StatusHistory).HasField("_statusHistory").UsePropertyAccessMode(PropertyAccessMode.Field);
            b.HasIndex(o => new { o.Status, o.CreationTime });
            b.HasIndex(o => o.CreatorId);
        });

        builder.Entity<OrderItem>(b =>
        {
            b.ToTable(AppTechCommerceConsts.DbTablePrefix + "OrderItems", AppTechCommerceConsts.DbSchema);
            b.ConfigureByConvention();
            b.Property(i => i.Quantity).IsRequired();
            b.Property(i => i.UnitPrice).HasColumnType("numeric(18,2)").IsRequired();
            b.HasOne<Product>().WithMany().HasForeignKey(i => i.ProductId).IsRequired().OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(i => i.OrderId);
            b.HasIndex(i => i.ProductId);
        });

        builder.Entity<OrderStatusHistory>(b =>
        {
            b.ToTable(AppTechCommerceConsts.DbTablePrefix + "OrderStatusHistories", AppTechCommerceConsts.DbSchema);
            b.ConfigureByConvention();
            b.Property(h => h.ToStatus).IsRequired();
            b.Property(h => h.OccurredAt).IsRequired();
            b.HasIndex(h => h.OrderId);
        });
    }
}
