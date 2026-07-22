namespace Web.Models
{
    public class User
    {
        public int Id { get; set; }

        public string FullName { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;

        public string Password { get; set; } = string.Empty;

        public string Phone { get; set; } = string.Empty;

        public string Address { get; set; } = string.Empty;

        public DateTime CreatedDate { get; set; }

        // Foreign Key
        public int RoleId { get; set; }

        // Navigation Property
        public Role Role { get; set; } = null!;
        public decimal Balance { get; set; }

        public bool IsActive { get; set; } = true;
    }
}