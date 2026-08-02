using MediatR;
using EnterpriseDeveloperPortal.Application.Administration.Interfaces;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.Administration.Commands.UpdateSetting;

/// <summary>Handles <see cref="UpdateSettingCommand"/> by updating the key, value, and description of an existing configuration setting.</summary>
public class UpdateSettingCommandHandler : IRequestHandler<UpdateSettingCommand, Result>
{
    private readonly ISettingRepository _repo;
    private readonly EnterpriseDeveloperPortal.Application.Common.Interfaces.IUnitOfWork _unitOfWork;

    public UpdateSettingCommandHandler(ISettingRepository repo, EnterpriseDeveloperPortal.Application.Common.Interfaces.IUnitOfWork unitOfWork)
    {
        _repo = repo;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(UpdateSettingCommand request, CancellationToken cancellationToken)
    {
        var existing = await _repo.GetByIdAsync(request.Id, cancellationToken);
        if (existing == null) return Result.Failure("Not found");

        existing.Key = request.Key;
        existing.Value = request.Value;
        existing.Description = request.Description;

        await _repo.UpdateAsync(existing, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
