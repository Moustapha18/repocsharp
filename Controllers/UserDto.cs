internal class UserDto
{
    public int Id { get; set; }
    public string NomComplet { get; set; } = default!;
    public string Email { get; set; } = default!;
    public string Role { get; set; } = default!;
    public int? DepartementId { get; set; }
}