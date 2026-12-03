using Catalog.Api.Models;

namespace Catalog.Api.Services;

public interface ITokenService
{
    string CreateToken(User user);
}