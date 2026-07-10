using WebApplication1.Models;

namespace WebApplication1.Services
{
    public interface IUserService
    {
        public void Login(User user);

        public void Register(User user);
        public void GetInfo(User user);
    }
}
