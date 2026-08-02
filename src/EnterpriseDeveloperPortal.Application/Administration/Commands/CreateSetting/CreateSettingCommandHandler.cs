using MediatR;
using EnterpriseDeveloperPortal.Application.Administration.Dtos;
using EnterpriseDeveloperPortal.Application.Administration.Interfaces;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.Administration.Commands.CreateSetting;

/// <summary>Handles <see cref="CreateSettingCommand"/> by persisting a new configuration setting and returning the created DTO.</summary>
public class CreateSettingCommandHandler : IRequestHandler<CreateSettingCommand, Result<SettingDto>>
{
    private readonly ISettingRepository _repo;
    private readonly EnterpriseDeveloperPortal.Application.Common.Interfaces.IUnitOfWork _unitOfWork;

    public CreateSettingCommandHandler(ISettingRepository repo, EnterpriseDeveloperPortal.Application.Common.Interfaces.IUnitOfWork unitOfWork)
    {
        _repo = repo;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<SettingDto>> Handle(CreateSettingCommand request, CancellationToken cancellationToken)
    {
        var setting = new EnterpriseDeveloperPortal.Domain.Entities.Setting { Id = Guid.NewGuid(), Key = request.Key, Value = request.Value, Description = request.Description };
        await _repo.AddAsync(setting, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var dto = new SettingDto { Id = setting.Id, Key = setting.Key, Value = setting.Value, Description = setting.Description };
        return Result<SettingDto>.Success(dto);
    }
}
