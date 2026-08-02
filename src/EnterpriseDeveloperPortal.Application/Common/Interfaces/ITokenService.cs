namespace EnterpriseDeveloperPortal.Application.Common.Interfaces;

public interface ITokenService
{
    string CreateToken(Guid externalUserId, IEnumerable<string> permissions);
}
