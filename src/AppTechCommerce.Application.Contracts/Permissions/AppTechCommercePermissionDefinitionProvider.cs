using AppTechCommerce.Localization;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Localization;
using Volo.Abp.MultiTenancy;

namespace AppTechCommerce.Permissions;

public class AppTechCommercePermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        var myGroup = context.AddGroup(AppTechCommercePermissions.GroupName);

        var productsPermission = myGroup.AddPermission(AppTechCommercePermissions.Products.Default, L("Permission:Products"));
        productsPermission.AddChild(AppTechCommercePermissions.Products.Create, L("Permission:Products.Create"));
        productsPermission.AddChild(AppTechCommercePermissions.Products.Edit, L("Permission:Products.Edit"));
        productsPermission.AddChild(AppTechCommercePermissions.Products.Delete, L("Permission:Products.Delete"));

        var ordersPermission = myGroup.AddPermission(AppTechCommercePermissions.Orders.Default, L("Permission:Orders"));
        ordersPermission.AddChild(AppTechCommercePermissions.Orders.Create, L("Permission:Orders.Create"));
        ordersPermission.AddChild(AppTechCommercePermissions.Orders.Cancel, L("Permission:Orders.Cancel"));
        ordersPermission.AddChild(AppTechCommercePermissions.Orders.Manage, L("Permission:Orders.Manage"));
    }

    private static LocalizableString L(string name)
    {
        return LocalizableString.Create<AppTechCommerceResource>(name);
    }
}
