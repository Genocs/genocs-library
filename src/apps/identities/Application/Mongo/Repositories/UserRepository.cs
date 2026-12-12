using Genocs.Identities.Application.Domain.Entities;
using Genocs.Identities.Application.Domain.Repositories;
using Genocs.Identities.Application.Mongo.Documents;
using Genocs.Persistence.MongoDB.Domain.Repositories;

namespace Genocs.Identities.Application.Mongo.Repositories;

public class UserRepository : IUserRepository
{
    private readonly IMongoBaseRepository<UserDocument, Guid> _repository;

    public UserRepository(IMongoBaseRepository<UserDocument, Guid> repository)
    {
        _repository = repository;
    }

    public async Task<User?> GetAsync(AggregateId id, CancellationToken cancellationToken = default)
    {
        var document = await _repository.GetAsync(id, cancellationToken);
        return document?.ToEntity();
    }

    public async Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return null;
        }

        var document = await _repository.GetAsync(x => x.Email == email.ToLowerInvariant(), cancellationToken);
        return document?.ToEntity();
    }

    public async Task<User?> GetByNameAsync(string name, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        var document = await _repository.GetAsync(x => x.Name == name, cancellationToken);
        return document?.ToEntity();
    }

    public Task AddAsync(User user, CancellationToken cancellationToken = default)
        => _repository.AddAsync(new UserDocument(user), cancellationToken);

    public Task UpdateAsync(User user, CancellationToken cancellationToken = default)
        => _repository.UpdateAsync(new UserDocument(user), cancellationToken);
}