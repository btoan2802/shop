using Web.Models;

namespace Web.Services.Interfaces
{
    public interface IUserService
    {
        User? Login(string username, string password);

        List<User> GetAll();

        User? GetById(int id);

        void Add(User user);

        void Update(User user);

        void Delete(int id);

        void AddBalance(int userId, decimal amount);
    }
}