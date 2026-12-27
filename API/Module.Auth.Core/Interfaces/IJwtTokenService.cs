using System.Threading.Tasks;
using Module.Auth.Core.Entities;

namespace Module.Auth.Core.Interfaces
{
    public interface IJwtTokenService
    {
        string GenerateToken(User user);
    }
}
