using System;
using System.Linq;
using webstie_BanSach.Models;

namespace webstie_BanSach.Business
{
    public sealed class PaymentMethodMgmt_ctrl : AdminList
    {
        protected override IQueryable<ManagementRow> Rows(DatabaseDataContext db, AdminQuery filter)
        {
            return db.PaymentMethods.Select(m => new ManagementRow {
                Id = m.MethodId, Code = m.MethodCode, Label = m.MethodName, Active = m.IsActive
            });
        }

        protected override bool DefaultAscending => true;

        public bool Save(long id, string code, string label, bool active)
        {
            if (!System.Text.RegularExpressions.Regex.IsMatch(code ?? "", @"^[A-Za-z0-9_-]{1,32}$") || String.IsNullOrWhiteSpace(label) || label.Length > 100)
                return false;
            using (var db = new DatabaseDataContext())
            {
                var method = new PaymentMethod { MethodCode = code };
                if (id == 0)
                {
                    if (db.PaymentMethods.Any(m => m.MethodCode == code)) return false;
                    db.PaymentMethods.InsertOnSubmit(method);
                }
                else
                {
                    method = db.PaymentMethods.SingleOrDefault(m => m.MethodId == id && m.MethodCode == code);
                    if (method == null) return false;
                }
                method.MethodName = label.Trim();
                method.IsActive = active;
                db.SubmitChanges();
                return true;
            }
        }
    }
}
