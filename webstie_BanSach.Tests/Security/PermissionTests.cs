using System;
using System.Security.Principal;
using System.Web;
using System.Web.Mvc;
using System.Web.Routing;
using Moq;
using webstie_BanSach.Security;
using webstie_BanSach.Security.Rbac;
using Xunit;

namespace webstie_BanSach.Tests.Security
{
    public class PermissionTests
    {
        [Theory]
        [InlineData("admin", Permissions.Dashboard, true)]
        [InlineData("ADMIN", Permissions.Orders, true)]
        [InlineData("ADMIN", Permissions.Cart, false)]
        [InlineData("CUSTOMER", Permissions.Checkout, true)]
        [InlineData("customer", Permissions.Cancel, true)]
        [InlineData("CUSTOMER", Permissions.Orders, false)]
        [InlineData("CUSTOMER", "CART.MANAGE_OWN", false)]
        [InlineData("CUSTOMER", null, false)]
        [InlineData("ADMIN", "unknown.permission", false)]
        [InlineData("UNKNOWN", Permissions.ProfileRead, false)]
        public void Can_RoleAndPermission_EnforcesGrant(string role, string permission, bool expected)
        {
            var user = new CustomerPrincipal(1, "Fixture", role);

            var allowed = PermissionService.Default.Can(user, permission);

            Assert.Equal(expected, allowed);
        }

        [Fact]
        public void Can_UntrustedPrincipal_RejectsClaimedAdminRole()
        {
            var user = new GenericPrincipal(new GenericIdentity("1"), new[] { "ADMIN" });

            Assert.False(PermissionService.Default.Can(user, Permissions.Dashboard));
        }

        [Fact]
        public void Can_Guest_DeniesCustomerGrant()
        {
            Assert.False(PermissionService.Default.Can(null, Permissions.Checkout));
        }

        [Fact]
        public void Can_NonPositiveUserId_DeniesAdminGrant()
        {
            var user = new CustomerPrincipal(0, "Fixture", "ADMIN");

            Assert.False(PermissionService.Default.Can(user, Permissions.Books));
        }

        [Theory]
        [InlineData(false, 403)]
        [InlineData(true, 200)]
        public void OnAuthorization_FromCart_RequiresBothGrants(bool allowCart, int expected)
        {
            var user = new CustomerPrincipal(1, "Fixture", "CUSTOMER");
            var grants = new Mock<IPermissionService>(MockBehavior.Strict);
            grants.Setup(x => x.Can(user, Permissions.Checkout)).Returns(true);
            grants.Setup(x => x.Can(user, Permissions.Cart)).Returns(allowCart);
            var context = Context("FromCart", user);

            new PermissionFilter(grants.Object).OnAuthorization(context);

            Assert.Equal(expected, context.Result == null ? 200 : Assert.IsType<HttpStatusCodeResult>(context.Result).StatusCode);
            grants.VerifyAll();
        }

        [Theory]
        [InlineData("BuyNow", true)]
        [InlineData("Place", true)]
        [InlineData("FromCart", false)]
        [InlineData("Voucher", false)]
        public void OnAuthorization_GuestCheckout_OnlyAllowsGuestActions(string action, bool allowed)
        {
            var context = Context(action, null);

            new PermissionFilter(PermissionService.Default).OnAuthorization(context);

            if (allowed) Assert.Null(context.Result);
            else Assert.Equal(401, Assert.IsType<HttpStatusCodeResult>(context.Result).StatusCode);
        }

        [Fact]
        public void OnAuthorization_ActionWithoutPolicy_DeniesAuthenticatedUser()
        {
            var context = Context("Place", new CustomerPrincipal(1, "Fixture", "CUSTOMER"));
            var action = new Mock<ActionDescriptor>();
            action.SetupGet(a => a.ControllerDescriptor).Returns(context.ActionDescriptor.ControllerDescriptor);
            action.Setup(a => a.GetCustomAttributes(typeof(RequirePermissionAttribute), false)).Returns(new object[0]);
            context.ActionDescriptor = action.Object;

            new PermissionFilter(PermissionService.Default).OnAuthorization(context);

            Assert.Equal(403, Assert.IsType<HttpStatusCodeResult>(context.Result).StatusCode);
        }

        [Fact]
        public void OnAuthorization_GuestOnHomePage_AllowsPublicGet()
        {
            var context = Context("Index", null, typeof(Controllers.HomeController), "GET");

            new PermissionFilter(PermissionService.Default).OnAuthorization(context);

            Assert.Null(context.Result);
        }

        [Fact]
        public void OnException_OwnershipFailure_HidesResourceWithNotFound()
        {
            var context = new ExceptionContext(Context("FromCart", null),
                new webstie_BanSach.Business.Customer.OwnedResourceNotFoundException());

            new PermissionFilter(PermissionService.Default).OnException(context);

            Assert.True(context.ExceptionHandled);
            Assert.IsType<HttpNotFoundResult>(context.Result);
        }

        private static AuthorizationContext Context(string name, IPrincipal user, Type controller = null, string verb = "POST")
        {
            var http = new Mock<HttpContextBase>();
            http.SetupGet(h => h.User).Returns(user);
            http.SetupGet(h => h.Response.Cache).Returns(Mock.Of<HttpCachePolicyBase>());
            http.SetupGet(h => h.Request.HttpMethod).Returns(verb);
            http.SetupGet(h => h.Request.Headers).Returns(new System.Collections.Specialized.NameValueCollection());
            http.SetupGet(h => h.Request["X-Requested-With"]).Returns((string)null);
            var type = controller ?? typeof(Controllers.CheckoutController);
            var action = new ReflectedActionDescriptor(type.GetMethod(name), name, new ReflectedControllerDescriptor(type));
            return new AuthorizationContext(new ControllerContext(http.Object, new RouteData(), Mock.Of<ControllerBase>()), action);
        }
    }
}
