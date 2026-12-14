using System.ComponentModel.DataAnnotations;

namespace webstie_BanSach.ViewModels
{
    public sealed class ChangePasswordViewModel
    {
        [Required(ErrorMessage = "Vui lòng nhập mật khẩu hiện tại.")]
        [StringLength(255, ErrorMessage = "Mật khẩu không hợp lệ.")]
        public string CurrentPassword { get; set; }
        [Required(ErrorMessage = "Vui lòng nhập mật khẩu mới.")]
        [StringLength(255, ErrorMessage = "Mật khẩu mới tối đa 255 ký tự.")]
        public string NewPassword { get; set; }
        [Required(ErrorMessage = "Vui lòng xác nhận mật khẩu mới.")]
        [StringLength(255, ErrorMessage = "Mật khẩu xác nhận tối đa 255 ký tự.")]
        public string ConfirmPassword { get; set; }
    }
}
