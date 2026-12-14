using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Transactions;
using webstie_BanSach.Models;
using webstie_BanSach.Security;
using webstie_BanSach.ViewModels;

namespace webstie_BanSach.Business.Customer
{
    public sealed class AddressException : InvalidOperationException { public AddressException(string message) : base(message) { } }
    public sealed class AddressService
    {
        private static string Version(long id, DateTime updated) { return RegistrationOtp.Key("address-version\n" + id + "\n" + updated.Ticks); }
        public static bool ValidPhone(string value) { return Regex.IsMatch(value ?? "", @"^(0[0-9]{9}|\+84[0-9]{9})$"); }
        public static bool ValidText(string value, int max) { return !string.IsNullOrWhiteSpace(value) && value.Length <= max && !value.Any(char.IsControl); }
        public static bool ValidPostal(string value) { return string.IsNullOrEmpty(value) || Regex.IsMatch(value, @"^[0-9]{5,6}$"); }
        private static void LockUser(DatabaseDataContext db, long userId) {
            var user = db.ExecuteQuery<long>("SELECT u.UserId FROM dbo.Users u WITH (UPDLOCK,HOLDLOCK) JOIN dbo.Roles r ON r.RoleId=u.RoleId WHERE u.UserId={0} AND u.IsActive=1 AND r.RoleName='CUSTOMER'", userId).ToList();
            if (user.Count != 1) throw new AddressException("Tài khoản không còn hợp lệ.");
        }
        private static TransactionScope Transaction() { return new TransactionScope(TransactionScopeOption.Required, new TransactionOptions { IsolationLevel = IsolationLevel.Serializable, Timeout = TimeSpan.FromSeconds(30) }); }
        public IList<AddressItem> List(long userId) {
            using (var db = new DatabaseDataContext()) {
                var list = db.Addresses.Where(a => a.UserId == userId && !a.IsDeleted).OrderByDescending(a => a.IsDefault).ThenBy(a => a.AddressId)
                    .Select(a => new AddressItem { Id=a.AddressId, Name=a.RecipientName, Phone=a.PhoneNumber, Line=a.AddressLine1, City=a.City, PostalCode=a.PostalCode, IsDefault=a.IsDefault, UpdatedAtUtc=a.UpdatedAtUtc }).ToList();
                foreach (var item in list) item.Version = Version(item.Id, item.UpdatedAtUtc);
                return list;
            }
        }
        public AddressItem Get(long userId, long id) {
            using (var db = new DatabaseDataContext()) {
                var item=db.Addresses.Where(a=>a.UserId==userId && a.AddressId==id && !a.IsDeleted)
                    .Select(a=>new AddressItem { Id=a.AddressId, Name=a.RecipientName, Phone=a.PhoneNumber, Line=a.AddressLine1, City=a.City, PostalCode=a.PostalCode, IsDefault=a.IsDefault, UpdatedAtUtc=a.UpdatedAtUtc }).SingleOrDefault();
                if(item!=null) item.Version=Version(item.Id,item.UpdatedAtUtc); return item;
            }
        }
        public static bool Usable(AddressItem a) { return a != null && ValidText(a.Name,128) && ValidPhone(a.Phone) && ValidText(a.Line,255) && ValidText(a.City,100) && a.Name == a.Name.Trim() && a.Line == a.Line.Trim() && a.City == a.City.Trim(); }
        public long Save(long userId, AddressRequest request, string line) {
            using (var tx = Transaction()) using (var db = new DatabaseDataContext()) {
                LockUser(db,userId);
                var items = db.Addresses.Where(a => a.UserId == userId && !a.IsDeleted).OrderBy(a => a.AddressId).ToList();
                var existing = request.AddressId.HasValue ? items.SingleOrDefault(a => a.AddressId == request.AddressId.Value) : null;
                if (request.AddressId.HasValue && existing == null) throw new OwnedResourceNotFoundException();
                if (request.AddressId.HasValue && !AuthSessions.FixedTimeEquals(request.Version, Version(existing.AddressId,existing.UpdatedAtUtc))) throw new AddressException("Địa chỉ không còn tồn tại hoặc đã thay đổi. Vui lòng tải lại.");
                if (items.Any(a => a != existing && a.RecipientName == request.RecipientName && a.PhoneNumber == request.PhoneNumber && a.City == request.City && a.AddressLine1 == line && (a.PostalCode ?? "") == (request.PostalCode ?? ""))) throw new AddressException("Địa chỉ này đã có trong sổ địa chỉ.");
                var makeDefault = request.IsDefault || items.Count == 0 || (existing != null && existing.IsDefault) || !items.Any(a => a.IsDefault);
                var now = DateTime.UtcNow;
                if (makeDefault) foreach (var a in items.Where(a => a != existing && a.IsDefault)) { a.IsDefault=false; a.UpdatedAtUtc=now; }
                db.SubmitChanges();
                if (existing == null) { existing = new Address { UserId=userId, CreatedAtUtc=now, IsDeleted=false }; db.Addresses.InsertOnSubmit(existing); }
                if (existing.RecipientName != request.RecipientName || existing.PhoneNumber != request.PhoneNumber || existing.AddressLine1 != line || existing.City != request.City || (existing.PostalCode ?? "") != (request.PostalCode ?? "") || existing.IsDefault != makeDefault) {
                    existing.RecipientName=request.RecipientName; existing.PhoneNumber=request.PhoneNumber; existing.AddressLine1=line; existing.City=request.City; existing.PostalCode=string.IsNullOrEmpty(request.PostalCode) ? null : request.PostalCode; existing.IsDefault=makeDefault; existing.UpdatedAtUtc=now;
                }
                db.SubmitChanges(); var id = existing.AddressId; tx.Complete(); return id;
            }
        }
        public void SetDefault(long userId, long id) {
            using (var tx=Transaction()) using (var db=new DatabaseDataContext()) {
                LockUser(db,userId); var items=db.Addresses.Where(a=>a.UserId==userId && !a.IsDeleted).OrderBy(a=>a.AddressId).ToList();
                var target=items.SingleOrDefault(a=>a.AddressId==id); if (target==null) throw new OwnedResourceNotFoundException();
                var now=DateTime.UtcNow; foreach(var a in items.Where(a=>a.IsDefault && a.AddressId!=id)) { a.IsDefault=false; a.UpdatedAtUtc=now; }
                db.SubmitChanges(); if (!target.IsDefault) { target.IsDefault=true; target.UpdatedAtUtc=now; db.SubmitChanges(); } tx.Complete();
            }
        }
        public void Delete(long userId, long id) {
            using (var tx=Transaction()) using (var db=new DatabaseDataContext()) {
                LockUser(db,userId); var items=db.Addresses.Where(a=>a.UserId==userId && !a.IsDeleted).OrderBy(a=>a.AddressId).ToList();
                var target=items.SingleOrDefault(a=>a.AddressId==id); if(target==null) throw new OwnedResourceNotFoundException();
                var now=DateTime.UtcNow; target.IsDeleted=true; target.IsDefault=false; target.DeletedAtUtc=now; target.UpdatedAtUtc=now; db.SubmitChanges();
                var remaining=items.Where(a=>a.AddressId!=id).ToList(); if (remaining.Count>0 && !remaining.Any(a=>a.IsDefault)) { remaining[0].IsDefault=true; remaining[0].UpdatedAtUtc=now; db.SubmitChanges(); } tx.Complete();
            }
        }
        public static void VerifyCheckout(DatabaseDataContext db, long userId, long id, string version, string name, string phone, string line, string city) {
            var item=db.Addresses.Where(a=>a.UserId==userId && a.AddressId==id && !a.IsDeleted).Select(a=>new AddressItem { Id=a.AddressId, Name=a.RecipientName, Phone=a.PhoneNumber, Line=a.AddressLine1, City=a.City, UpdatedAtUtc=a.UpdatedAtUtc }).SingleOrDefault();
            if (item == null) throw new OwnedResourceNotFoundException();
            if (!Usable(item) || !AuthSessions.FixedTimeEquals(version, Version(item.Id,item.UpdatedAtUtc)) || item.Name!=name || item.Phone!=phone || item.Line!=line || item.City!=city)
                throw new AddressException("Địa chỉ đã thay đổi hoặc không còn khả dụng. Vui lòng chọn và xác nhận lại.");
        }
    }
}
