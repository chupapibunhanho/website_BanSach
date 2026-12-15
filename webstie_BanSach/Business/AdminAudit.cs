using System;

namespace webstie_BanSach.Business
{
    internal static class AdminAudit
    {
        // No approved transactional destination in the 18-table schema. Fail before any side effect.
        internal const string Unavailable = "Chưa cấu hình nơi lưu nhật ký quản trị. Không thể ghi thay đổi.";
        internal static bool Available => false;

        public static void Record(long actorId, string operation, string target)
        {
            throw new InvalidOperationException(Unavailable);
        }

        public static void RecordCancellation(long orderId, string previousStatus, string reason)
        {
            throw new InvalidOperationException(Unavailable);
        }
    }
}
