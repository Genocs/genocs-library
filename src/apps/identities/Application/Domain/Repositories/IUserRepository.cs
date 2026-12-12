using Genocs.Identities.Application.Domain.Entities;

namespace Genocs.Identities.Application.Domain.Repositories;

public interface IUserRepository
{
    Task<User?> GetAsync(AggregateId id, CancellationToken cancellationToken = default);
    Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);
    Task<User?> GetByNameAsync(string name, CancellationToken cancellationToken = default);
    Task AddAsync(User user, CancellationToken cancellationToken = default);
    Task UpdateAsync(User user, CancellationToken cancellationToken = default);
}