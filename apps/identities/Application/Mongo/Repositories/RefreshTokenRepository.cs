using Genocs.Identities.Application.Domain.Entities;
using Genocs.Identities.Application.Domain.Repositories;
using Genocs.Identities.Application.Mongo.Documents;
using Genocs.Persistence.MongoDB.Domain.Repositories;

namespace Genocs.Identities.Application.Mongo.Repositories;

public class RefreshTokenRepository(IMongoBaseRepository<RefreshTokenDocument, Guid> repository) : IRefreshTokenRepository
{
    private readonly IMongoBaseRepository<RefreshTokenDocument, Guid> _repository = repository;

    public async Task<RefreshToken?> GetAsync(string token, CancellationToken cancellationToken = default)
    {
        var refreshToken = await _repository.GetAsync(x => x.Token == token, cancellationToken);
        return refreshToken?.ToEntity();
    }

    public Task AddAsync(RefreshToken refreshToken, CancellationToken cancellationToken = default)
        => _repository.AddAsync(new RefreshTokenDocument(refreshToken), cancellationToken);

    public Task UpdateAsync(RefreshToken refreshToken, CancellationToken cancellationToken = default)
        => _repository.UpdateAsync(new RefreshTokenDocument(refreshToken), cancellationToken);
}