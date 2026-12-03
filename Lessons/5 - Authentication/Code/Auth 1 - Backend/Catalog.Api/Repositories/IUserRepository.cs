using Catalog.Api.Models;

namespace Catalog.Api.Repositories;

public interface IUserRepository : IRepository<User>
{
    Task<User?> GetByUsernameAsync(string username);
}