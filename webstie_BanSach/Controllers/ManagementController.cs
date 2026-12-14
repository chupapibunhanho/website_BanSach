using System.Linq;
using System.Collections.Generic;
using webstie_BanSach.Models;
using System;
using System.Web.Mvc;
using System.Text.RegularExpressions;
using webstie_BanSach.Business;
using webstie_BanSach.Security.Rbac;

namespace webstie_BanSach.Controllers
{
    public class CustomerProfile
    {
        public long Id { get; set; }
        public string Email { get; set; }
        public string FullName { get; set; }
        public bool Active { get; set; }
        public DateTime Created { get; set; }
        public List<Address> Addresses { get; set; }
        public List<Order> Orders { get; set; }
    }

    public class CustomerMgmtController : ManagementBase
    {
        [RequirePermission(Permissions.Customers)]
        [HttpGet]
        public ActionResult CustomerList()
        {
            return Page("Khách hàng", "CustomerList", @"SELECT UserId Id, Email Code, FullName Label, IsActive Active
                FROM Users u JOIN Roles r ON u.RoleId=r.RoleId WHERE RoleName='CUSTOMER'");
        }

        [RequirePermission(Permissions.Customers)]
        [HttpGet]
        public ActionResult CustomerDetail(long? id) => LoadCustomer(id, false);
        [RequirePermission(Permissions.Customers)]
        [HttpGet]
        public ActionResult UpdateCustomer(long? id) => LoadCustomer(id, true);

        private ActionResult LoadCustomer(long? id, bool edit)
        {
            if (!id.HasValue)
            {
                TempData["CustomerHint"] = edit ? "Chọn Cập nhật ở dòng khách hàng cần sửa." : "Chọn Xem chi tiết ở dòng khách hàng cần xem.";
                return RedirectToAction("CustomerList");
            }
            using (var db = new DatabaseDataContext())
            {
                db.DeferredLoadingEnabled = false;
                var profile = db.Users.Where(u => u.UserId == id.Value && u.Role.RoleName == "CUSTOMER")
                    .Select(u => new CustomerProfile {
                        Id = u.UserId, FullName = u.FullName, Email = u.Email,
                        Active = u.IsActive, Created = u.CreatedAtUtc
                    }).SingleOrDefault();
                if (profile == null) return HttpNotFound();
                if (!edit)
                {
                    profile.Addresses = db.Addresses.Where(a => a.UserId == profile.Id && !a.IsDeleted)
                        .OrderByDescending(a => a.IsDefault).ThenByDescending(a => a.UpdatedAtUtc).ToList();
                    profile.Orders = db.Orders.Where(o => o.UserId == profile.Id)
                        .OrderByDescending(o => o.CreatedAtUtc).ToList();
                }
                ViewBag.Edit = edit;
                return View("CustomerProfile", profile);
            }
        }

        private const string CustomerOnly = " WHERE UserId={0} AND RoleId IN (SELECT RoleId FROM Roles WHERE RoleName='CUSTOMER')";

        [RequirePermission(Permissions.Customers)]
        [HttpPost]
        public JsonResult Update(long id, string email, string fullName, bool? active)
        {
            email = (email ?? "").Trim();
            fullName = (fullName ?? "").Trim();
            if (id <= 0 || !active.HasValue || fullName.Length == 0 || fullName.Length > 128 ||
                email.Length > 255 || !Regex.IsMatch(email, @"^[!-?A-~]+@[!-?A-~]+\.[a-zA-Z]+$")) return Invalid();
            return Change("UPDATE Users SET Email={1}, FullName={2}, IsActive={3}" + CustomerOnly,
                id, email, fullName, active.Value);
        }

        [RequirePermission(Permissions.Customers)]
        [HttpPost]
        public JsonResult Delete(long id)
        {
            return Change("UPDATE Users SET IsActive=0" + CustomerOnly + " AND IsActive=1", id);
        }
    }
    public class CouponMgmtController : ManagementBase
    {
        private ActionResult Coupons(long? id)
        {
            return Page("Mã giảm giá", "CouponList", @"SELECT CouponId Id, Code, Type Label, Value Amount,
                MaxUses [Limit], UsedCount Used, IsActive Active FROM Coupons", "Coupon", id);
        }
        [RequirePermission(Permissions.Coupons)]
        [HttpGet]
        public ActionResult CouponList() => Coupons(null);
        [RequirePermission(Permissions.Coupons)]
        [HttpGet]
        public ActionResult AddCoupon() => Coupons(0);
        [RequirePermission(Permissions.Coupons)]
        [HttpGet]
        public ActionResult UpdateCoupon(long? id) => Coupons(id);

        [RequirePermission(Permissions.Coupons)]
        [HttpPost]
        public JsonResult Save(long id, string code, string label, decimal amount, int? limit, bool active)
        {
            if (!Regex.IsMatch(code ?? "", @"^[A-Za-z0-9_-]{1,30}$") || (label != "PERCENT" && label != "AMOUNT")
                || amount <= 0 || amount >= 10000000000m || (label == "PERCENT" && amount > 100)
                || limit < 0 || Decimal.Round(amount,2) != amount) return Invalid();
            if (id == 0)
                return Change(@"INSERT Coupons(Code,Type,Value,MaxUses,IsActive,UsedCount,CreatedAtUtc)
                    VALUES({0},{1},{2},NULLIF({3},-1),{4},0,SYSUTCDATETIME())", code, label, amount, limit ?? -1, active);
            return Change(@"UPDATE Coupons SET Code={0},Type={1},Value={2},MaxUses=NULLIF({3},-1),IsActive={4}
                WHERE CouponId={5} AND ({3}=-1 OR UsedCount<={3})
                AND ((Code={0} AND Type={1} AND Value={2}) OR NOT EXISTS
                (SELECT 1 FROM CouponRedemptions WHERE CouponId={5}))", code, label, amount, limit ?? -1, active, id);
        }
    }

    public class PaymentMethodMgmtController : ManagementBase
    {
        private ActionResult Methods(long? id)
        {
            return Page("Phương thức thanh toán", "PaymentMethodList", @"SELECT CAST(MethodId AS bigint) Id,
                MethodCode Code, MethodName Label, IsActive Active FROM PaymentMethods", "PaymentMethod", id);
        }
        [RequirePermission(Permissions.Payments)]
        [HttpGet]
        public ActionResult PaymentMethodList() => Methods(null);
        [RequirePermission(Permissions.Payments)]
        [HttpGet]
        public ActionResult AddPaymentMethod() => Methods(0);
        [RequirePermission(Permissions.Payments)]
        [HttpGet]
        public ActionResult UpdatePaymentMethod(long? id) => Methods(id);

        [RequirePermission(Permissions.Payments)]
        [HttpPost]
        public JsonResult Save(long id, string code, string label, bool active)
        {
            if (!Regex.IsMatch(code ?? "", @"^[A-Za-z0-9_-]{1,32}$") || String.IsNullOrWhiteSpace(label) || label.Length > 100)
                return Invalid();
            if (id == 0) return Change("INSERT PaymentMethods(MethodCode,MethodName,IsActive) VALUES({0},{1},{2})", code, label.Trim(), active);
            return Change("UPDATE PaymentMethods SET MethodName={0},IsActive={1} WHERE MethodId={2} AND MethodCode={3}", label.Trim(), active, id, code);
        }
    }

    public class ReviewMgmtController : ManagementBase
    {
        [RequirePermission(Permissions.Reviews)]
        [HttpGet]
        public ActionResult ReviewList()
        {
            return Page("Đánh giá", "ReviewList", @"SELECT CAST(ReviewId AS bigint) Id, b.Title Code,
                CONCAT(u.FullName,' · ',Rating,N' sao · ',r.Title,' ',r.Comment) Label, Approved Active, CAST(r.Rating AS int) Stars
                FROM BookReviews r JOIN Books b ON b.BookId=r.BookId JOIN Users u ON u.UserId=r.UserId
                WHERE r.IsDeleted=0");
        }
        [RequirePermission(Permissions.Reviews)]
        [HttpPost]
        public JsonResult Save(long id, bool active) => Change("UPDATE BookReviews SET Approved={0},UpdatedAtUtc=SYSUTCDATETIME() WHERE ReviewId={1} AND IsDeleted=0",active,id);
    }

    public class RevenueController : ManagementBase
    {
        [RequirePermission(Permissions.Revenue)]
        [HttpGet]
        public ActionResult Revenue()
        {
            return Page("Doanh thu theo tháng", "Revenue", @"SELECT CONVERT(char(7),DATEADD(hour,7,CreatedAtUtc),120) Code,
                COUNT(*) Used,SUM(GrandTotal) Amount FROM Orders WHERE StatusCode='COMPLETED'
                GROUP BY CONVERT(char(7),DATEADD(hour,7,CreatedAtUtc),120)");
        }
    }
}
