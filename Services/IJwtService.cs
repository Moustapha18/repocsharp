using RHWebApp1.Models;

namespace RHWebApp1.Services
{
    public interface IJwtService
    {
        string GenerateToken(Utilisateur user);
    }
}
