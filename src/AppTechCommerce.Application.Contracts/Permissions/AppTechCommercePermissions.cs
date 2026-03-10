namespace AppTechCommerce.Permissions;

public static class AppTechCommercePermissions
{
    public const string GroupName = "AppTechCommerce";

    public static class Products
    {
        public const string Default = GroupName + ".Products";
        public const string Create = Default + ".Create";
        public const string Edit = Default + ".Edit";
        public const string Delete = Default + ".Delete";
    }

    public static class Orders
    {
        public const string Default = GroupName + ".Orders";
        public const string Create  = Default + ".Create";
        public const string Cancel  = Default + ".Cancel";
        public const string Manage  = Default + ".Manage";   // advance status: Processing, Completed
    }
}
