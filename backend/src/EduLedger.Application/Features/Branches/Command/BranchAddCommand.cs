using EduLedger.Domain.Entities;
using Cortex.Mediator.Commands;

namespace EduLedger.Application.Features.Branches.Command;

public class BranchAddCommand : ICommand<Branch>
{
    public string Name { get; set; } = string.Empty;
    public string? Address { get; set; }
    public bool IsActive { get; set; }
}