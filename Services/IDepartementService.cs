using System.Collections.Generic;
using System.Threading.Tasks;
using RHWebApp1.Models;
using RHWebApp1.Models.DTOs;

namespace RHWebAPI.Services
{
    public interface IDepartementService
    {
        Task<IEnumerable<Departement>> GetAllAsync();
        Task<Departement?> GetByIdAsync(int id);
        Task<Departement> CreateAsync(CreateDepartementDto dto);
        Task<bool> UpdateAsync(int id, CreateDepartementDto dto);
        Task<bool> DeleteAsync(int id);

        // Récupérer l'id du département géré par un manager (ou null)
        Task<int?> GetDepartementIdByManagerIdAsync(int managerId);
    }
}
