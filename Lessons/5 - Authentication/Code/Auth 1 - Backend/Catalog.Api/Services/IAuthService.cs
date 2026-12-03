using Catalog.Api.Dtos;

namespace Catalog.Api.Services;

public interface IAuthService
{
    Task RegisterAsync(RegisterUserDto dto);
    Task<AuthResponseDto> LoginAsync(LoginUserDto dto);
}