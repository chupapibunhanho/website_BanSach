namespace webstie_BanSach.ViewModels
{
    public sealed class RegisterViewModel
    {
        public string FullName { get; set; }
        public string Email { get; set; }
        public string Phone { get; set; }
        public string Password { get; set; }
        public string ConfirmPassword { get; set; }
        public bool AgreeTerms { get; set; }
    }
}