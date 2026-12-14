using webstie_BanSach.Security;
using System;
using System.Runtime.Caching;
using System.Web;

namespace webstie_BanSach.Business.Customer
{
    // A handoff is issued only after authentication and is consumed once by the same user.
    public static class CheckoutHandoff
    {
        private const string CookieName = "bookstore_checkout_handoff";
        private static readonly MemoryCache Pending = new MemoryCache("CheckoutHandoffs");
        private static readonly object Sync = new object();
        private sealed class Entry { public long UserId; public CheckoutFlow Flow; }

        public static void Issue(HttpContextBase context, CheckoutFlow flow, long userId)
        {
            if (flow == null || flow.UserId.HasValue || flow.OrderId.HasValue || flow.ExpiresUtc <= DateTime.UtcNow) return;
            var token = RegistrationOtp.Token();
            var expiry = flow.ExpiresUtc < DateTime.UtcNow.AddMinutes(5) ? flow.ExpiresUtc : DateTime.UtcNow.AddMinutes(5);
            lock (Sync) Pending.Set(token, new Entry { UserId = userId, Flow = flow }, new DateTimeOffset(expiry));
            context.Response.Cookies.Add(new HttpCookie(CookieName, token) {
                HttpOnly = true, Secure = context.Request.IsSecureConnection, SameSite = SameSiteMode.Lax,
                Path = context.Request.ApplicationPath == "/" ? "/" : context.Request.ApplicationPath
            });
        }

        public static CheckoutFlow Consume(HttpContextBase context, long userId)
        {
            var cookie = context.Request.Cookies[CookieName];
            if (cookie == null || string.IsNullOrEmpty(cookie.Value) || cookie.Value.Length != 43) return null;
            Entry entry;
            lock (Sync) {
                entry = Pending.Get(cookie.Value) as Entry;
                if (entry == null || entry.UserId != userId) return null;
                Pending.Remove(cookie.Value);
            }
            context.Response.Cookies.Add(new HttpCookie(CookieName, "") { HttpOnly = true,
                Secure = context.Request.IsSecureConnection, SameSite = SameSiteMode.Lax,
                Expires = DateTime.UtcNow.AddDays(-1), Path = context.Request.ApplicationPath == "/" ? "/" : context.Request.ApplicationPath });
            return entry.Flow.ExpiresUtc > DateTime.UtcNow ? entry.Flow : null;
        }
    }
}
