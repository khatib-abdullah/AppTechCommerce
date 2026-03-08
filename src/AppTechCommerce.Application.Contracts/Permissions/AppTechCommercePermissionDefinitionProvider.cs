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

        //Define your own permissions here. Example:
        //myGroup.AddPermission(AppTechCommercePermissions.MyPermission1, L("Permission:MyPermission1"));
    }

    private static LocalizableString L(string name)
    {
        return LocalizableString.Create<AppTechCommerceResource>(name);
    }
}
