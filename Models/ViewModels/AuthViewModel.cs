namespace CpPfmeaDigitalization.Models.ViewModels
{
    public class RegisterViewModel
    {
        public string BadgeNumber { get; set; }
        public string FullName { get; set; }
        public string Email { get; set; }
        public string Password { get; set; }
        public string ConfirmPassword { get; set; }
    }
    public class LoginViewModel
    {
        public string BadgeNumber { get; set; }
        public string Password { get; set; }
    }
}
