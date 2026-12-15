using System;
using System.Collections.Generic;
using System.Security.Principal;

namespace webstie_BanSach.Security.Rbac
{
    public static class RolePermissions
    {
        private static readonly HashSet<string> Customer = new HashSet<string>(StringComparer.Ordinal)
        {
            Permissions.Cart, Permissions.Wishlist, Permissions.Checkout,
            Permissions.ProfileRead, Permissions.ProfileUpdate, Permissions.Password,
            Permissions.Addresses, Permissions.VoucherRead, Permissions.VoucherUse,
            Permissions.OrdersRead, Permissions.Cancel, Permissions.Reorder,
            Permissions.Review
        };

        private static readonly HashSet<string> Admin = new HashSet<string>(StringComparer.Ordinal)
        {
            Permissions.Dashboard, Permissions.Books, Permissions.Categories,
            Permissions.Authors, Permissions.Publishers, Permissions.Customers,
            Permissions.Orders, Permissions.Coupons, Permissions.Payments,
            Permissions.Reviews, Permissions.Revenue
        };

        private static HashSet<string> Grants(string role)
        {
            if (string.Equals(role, "CUSTOMER", StringComparison.OrdinalIgnoreCase)) return Customer;
            if (string.Equals(role, "ADMIN", StringComparison.OrdinalIgnoreCase)) return Admin;
            return null;
        }

        public static bool Known(string role) => Grants(role) != null;
        public static bool Allows(string role, string permission) => Grants(role)?.Contains(permission) == true;
    }

    public interface IPermissionService
    {
        bool Can(IPrincipal user, string permission);
    }

    public sealed class PermissionService : IPermissionService
    {
        public static readonly IPermissionService Default = new PermissionService();

        public bool Can(IPrincipal user, string permission)
        {
            var principal = user as CustomerPrincipal;
            return principal != null && principal.Identity.IsAuthenticated && principal.UserId > 0
                && RolePermissions.Allows(principal.RoleName, permission);
        }
    }
}
