using Cortex.Mediator.Commands;
using EduLedger.Application.Common.Caching;
using EduLedger.Application.Contracts;
using EduLedger.Application.Exceptions;
using EduLedger.Domain.Entities;
using EduLedger.Domain.Utilities;
using MapsterMapper;

namespace EduLedger.Application.Features.Branches.Command;

public class BranchAddCommandHandler : ICommandHandler<BranchAddCommand, Branch>
{
    private readonly IApplicationUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ICacheService _cache;

    public BranchAddCommandHandler(IApplicationUnitOfWork unitOfWork, IMapper mapper, ICacheService cache)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _cache = cache;
    }

    public async Task<Branch> Handle(BranchAddCommand command, CancellationToken cancellationToken)
    {
        var isDuplicateName = await _unitOfWork.BranchRepository.IsDuplicateBranchName(command.Name, null, cancellationToken);

        if (!isDuplicateName)
        {
            var branch = _mapper.Map<Branch>(command);
            branch.Id = IdentityGenerator.NewSequentialGuid();

            var (lastNumber, lastCode) = await _unitOfWork.BranchRepository.GetLastBranchIdentity(cancellationToken);
            branch.BranchNumber = (short)(lastNumber + 1);
            branch.Code = CodeGenerator.GenerateCode("B-", 3, lastCode);

            await _unitOfWork.BranchRepository.AddAsync(branch, cancellationToken);
            await _unitOfWork.SaveAsync(cancellationToken);
            await _cache.TryRemoveAsync(CacheKeys.BranchesAll, cancellationToken);

            return branch;
        }
        else
            throw new DuplicateDataException("Branch name is duplicate");
    }
}
