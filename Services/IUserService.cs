using System.Security.Claims;
using RHWepApp1.Models.DTOs;

internal interface IUserService
{
    Task CreateAsync(CreateUserDto dto, ClaimsPrincipal user);
    Task<bool> DeleteAsync(int id, ClaimsPrincipal user);
    Task GetAllAsync(string? role, int userId);
    Task GetByIdAsync(int id);
    Task<bool> UpdateAsync(int id, CreateUserDto dto, ClaimsPrincipal user);
}

public class CreateUserDto
{
}