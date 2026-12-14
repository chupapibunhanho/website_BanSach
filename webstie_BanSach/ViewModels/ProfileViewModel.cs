using System;
using System.ComponentModel.DataAnnotations;
using System.Globalization;

namespace webstie_BanSach.ViewModels
{
    public sealed class UpdateProfileRequest
    {
        [Required(ErrorMessage = "Vui lòng nhập họ và tên.")]
        [StringLength(128, ErrorMessage = "Họ và tên tối đa 128 ký tự.")]
        public string FullName { get; set; }
    }
    public sealed class ProfileViewModel
    {
        public string FullName { get; set; }
        public string Email { get; set; }
        public string OriginalName { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public string Initial { get { return InitialOf(FullName); } }
        public static string InitialOf(string name) {
            name = (name ?? "").Trim();
            return name.Length == 0 ? "?" : StringInfo.GetNextTextElement(name).ToUpperInvariant();
        }
        public DateTime JoinedVietnam { get { return DateTime.SpecifyKind(CreatedAtUtc, DateTimeKind.Utc).AddHours(7); } }
    }
}
