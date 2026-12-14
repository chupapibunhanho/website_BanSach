using System;
using System.Linq;
using webstie_BanSach.Models;

namespace webstie_BanSach.Business
{
    internal static class AdminAudit
    {
        // AuditLog has no entity mapping in the existing DBML.
        public static void Record(long actorId, string operation, string target)
        {
            using (var db = new DatabaseDataContext())
                db.ExecuteCommand("INSERT dbo.AuditLog(ActorId,Operation,Target) VALUES({0},{1},{2})",
                    actorId, operation, target);
        }
    }
}
