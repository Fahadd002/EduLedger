namespace EduLedger.Domain.DTOs;

public class PagedBranchListDTO
{
    public Guid Id { get; set; }
    public short BranchNumber { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Address { get; set; }
    public bool IsActive { get; set; }
}