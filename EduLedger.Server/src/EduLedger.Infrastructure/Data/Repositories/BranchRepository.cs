using EduLedger.Application.Contracts.Repositories;
using EduLedger.Application.Features.Branches.Query;
using EduLedger.Domain.DTOs;
using EduLedger.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EduLedger.Infrastructure.Data.Repositories;

public class BranchRepository : Repository<Branch, Guid>, IBranchRepository
{
    private readonly ApplicationDbContext _dbContext;

    public BranchRepository(ApplicationDbContext dbContext) : base(dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<(IList<PagedBranchListDTO> data, int total, int totalDisplay)> GetPagedBranches(GetAllBranchByPagingQuery query, CancellationToken cancellationToken)
    {
        var searchText = string.IsNullOrWhiteSpace(query.SearchText) ? null : query.SearchText.Trim();

        var (data, total, totalDisplay) = await GetDynamicAsync(
            x => searchText == null || x.Name.Contains(searchText) || x.Code.Contains(searchText) || (x.Address != null && x.Address.Contains(searchText)),
            string.IsNullOrWhiteSpace(query.SortText) ? "BranchNumber DESC" : query.SortText,
            null,
            query.PageIndex,
            query.PageSize,
            true,
            cancellationToken);

        return (data.Select(x => new PagedBranchListDTO
        {
            Id = x.Id,
            BranchNumber = x.BranchNumber,
            Code = x.Code,
            Name = x.Name,
            Address = x.Address,
            IsActive = x.IsActive
        }).ToList(), total, totalDisplay);
    }

    public async Task<IList<PagedBranchListDTO>> GetAllBranches(CancellationToken cancellationToken)
    {
        return await _dbContext.Branches
            .AsNoTracking()
            .OrderByDescending(x => x.BranchNumber)
            .Select(x => new PagedBranchListDTO
            {
                Id = x.Id,
                BranchNumber = x.BranchNumber,
                Code = x.Code,
                Name = x.Name,
                Address = x.Address,
                IsActive = x.IsActive
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> IsDuplicateBranchName(string name, Guid? id, CancellationToken cancellationToken)
    {
        if (!id.HasValue)
            return (await GetCountAsync(x => x.Name == name, cancellationToken)) > 0;
        else
            return (await GetCountAsync(x => x.Name == name && x.Id != id.Value, cancellationToken)) > 0;
    }

    public async Task<(short BranchNumber, string? Code)> GetLastBranchIdentity(CancellationToken cancellationToken)
    {
        var last = await _dbContext.Branches
            .OrderByDescending(x => x.BranchNumber)
            .Select(x => new { x.BranchNumber, x.Code })
            .FirstOrDefaultAsync(cancellationToken);

        return last is null ? ((short)0, null) : (last.BranchNumber, last.Code);
    }
}