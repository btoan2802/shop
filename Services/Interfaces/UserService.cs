using Microsoft.EntityFrameworkCore;
using Web.Models;
using Web.Services.Interfaces;

namespace Web.Services
{
    public class UserService : IUserService
    {
        private readonly AppDbContext _context;

        public UserService(AppDbContext context)
        {
            _context = context;
        }

        public User? Login(string username, string password)
        {
            return _context.Users
                .Include(x => x.Role)
                .FirstOrDefault(x =>
                    x.UserName == username &&
                    x.Password == password &&
                    x.IsActive);
        }

        public List<User> GetAll()
        {
            return _context.Users
                .Include(x => x.Role)
                .ToList();
        }

        public User? GetById(int id)
        {
            return _context.Users
                .FirstOrDefault(x => x.Id == id);
        }

        public void Add(User user)
        {
            _context.Users.Add(user);

            _context.SaveChanges();
        }

        public void Update(User user)
        {
            _context.Users.Update(user);

            _context.SaveChanges();
        }

        public void Delete(int id)
        {
            var user = GetById(id);

            if (user == null)
                return;

            _context.Users.Remove(user);

            _context.SaveChanges();
        }

        public void AddBalance(int userId, decimal amount)
        {
            var user = GetById(userId);

            if (user == null)
                return;

            user.Balance += amount;

            _context.SaveChanges();
        }
    }
}