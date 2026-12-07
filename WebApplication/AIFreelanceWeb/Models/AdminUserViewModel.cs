namespace AIFreelanceWeb.Models
{
    public class AdminUserViewModel
    {
        public int UserID { get; set; }

        public string FullName { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public string RoleName { get; set; } = string.Empty;

        public string AccountStatus { get; set; } = string.Empty;
    }
}