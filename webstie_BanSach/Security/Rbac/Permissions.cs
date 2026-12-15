namespace webstie_BanSach.Security.Rbac
{
    public static class Permissions
    {
        public const string Cart = "cart.manage_own";
        public const string Wishlist = "wishlist.manage_own";
        public const string Checkout = "checkout.customer";
        public const string ProfileRead = "profile.read_own";
        public const string ProfileUpdate = "profile.update_own";
        public const string Password = "password.change_own";
        public const string Addresses = "addresses.manage_own";
        public const string VoucherRead = "vouchers.read_own";
        public const string VoucherUse = "vouchers.use_own";
        public const string OrdersRead = "orders.read_own";
        public const string Cancel = "orders.cancel_own";
        public const string Reorder = "orders.reorder_own";
        public const string Review = "reviews.create_own";
        public const string Dashboard = "dashboard.view";
        public const string Books = "books.manage";
        public const string Categories = "categories.manage";
        public const string Authors = "authors.manage";
        public const string Publishers = "publishers.manage";
        public const string Customers = "customers.manage";
        public const string Orders = "orders.manage";
        public const string Coupons = "coupons.manage";
        public const string Payments = "payment_methods.manage";
        public const string Reviews = "reviews.manage";
        public const string Revenue = "revenue.view";
    }
}
