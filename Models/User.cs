namespace Web.Models
{
    public class User
    {
        public int Id { get; set; }

        public string FullName { get; set; }

        public string Email { get; set; }
        public string UserName { get; set; }

        public string Password { get; set; }

        public string Phone { get; set; }

        public string Address { get; set; }

        public DateTime CreatedDate { get; set; }

        // Foreign Key
        public int RoleId { get; set; }

        // Navigation Property
        public Role Role { get; set; }
        public decimal Balance { get; set; }

        public bool IsActive { get; set; } = true;
    }
}