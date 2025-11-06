using TodoListApp.WebApi.Identity;

namespace TodoListApp.WebApi.Services
{
    public interface ITokenService
    {
        string CreateToken(ApplicationUser user, IList<string> roles);
    }
}
