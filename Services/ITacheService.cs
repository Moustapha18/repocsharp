using System.Security.Claims;
using RHWebApp1.Models;
using RHWepApp1.Models;
using RHWepApp1.Models.DTOs;

public interface ITacheService
{
    Task<Tache> CreateAsync(CreateTacheDto dto, ClaimsPrincipal user);
    Task<bool> UpdateAsync(int id, CreateTacheDto dto, ClaimsPrincipal user);
    Task<bool> DeleteAsync(int id, ClaimsPrincipal user);
    Task<bool> MarquerCommeTermineeAsync(int id, ClaimsPrincipal user);
    Task<bool> UpdateStatutAsync(int id, string statut, ClaimsPrincipal user);


    Task<IReadOnlyList<Tache>> GetByUserIdAsync(int userId);
    Task<IReadOnlyList<Tache>> GetByDepartementIdAsync(int deptId);

    // ✅ celles à implémenter
    Task<IReadOnlyList<Tache>> GetAllAsync(ClaimsPrincipal user);
    Task<Tache?> GetByIdAsync(int id, ClaimsPrincipal user);

}
