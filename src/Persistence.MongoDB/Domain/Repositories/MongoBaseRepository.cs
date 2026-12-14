using System.Linq.Expressions;
using Genocs.Common.CQRS.Queries;
using Genocs.Common.Domain.Entities;
using Genocs.Common.Domain.Repositories;
using Genocs.Persistence.MongoDB.Repositories;
using MongoDB.Driver;
using MongoDB.Driver.Linq;

namespace Genocs.Persistence.MongoDB.Domain.Repositories;

internal class MongoBaseRepository<TEntity, TKey>(IMongoDatabase database, string collectionName) : IMongoBaseRepository<TEntity, TKey>
    where TEntity : IEntity<TKey>
{
    public IMongoCollection<TEntity> Collection { get; } = database.GetCollection<TEntity>(collectionName);

    /// <summary>
    /// It returns the Mongo Collection as Queryable.
    /// </summary>
    /// <returns>The Mongo Collection as Queryable.</returns>
    public IQueryable<TEntity> GetMongoQueryable()
    {
        return Collection.AsQueryable();
    }

    /// <summary>
    /// This method retrieves an entity from the Mongo Collection based on the provided ID.
    /// It uses the GetAsync method with a predicate to find the entity where the ID matches the provided ID. If no entity is found, it returns null.
    /// </summary>
    /// <param name="id">The ID of the entity to retrieve.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The entity if found; otherwise, null.</returns>
    public Task<TEntity> GetAsync(TKey id, CancellationToken cancellationToken = default)
        => Collection.Find(Builders<TEntity>.Filter.Eq(e => e.Id, id)).SingleOrDefaultAsync(cancellationToken);

    public Task<TEntity> GetAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken cancellationToken = default)
        => Collection.Find(predicate).SingleOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<TEntity>> FindAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken cancellationToken = default)
        => await Collection.Find(predicate).ToListAsync(cancellationToken);

    public Task<PagedResult<TEntity>> BrowseAsync<TQuery>(Expression<Func<TEntity, bool>> predicate, TQuery query, CancellationToken cancellationToken = default)
        where TQuery : IPagedQuery
        => Collection.AsQueryable().Where(predicate).PaginateAsync(query, cancellationToken);

    /// <summary>
    /// It adds an entity to the Mongo Collection.
    /// </summary>
    /// <param name="entity">The entity to add.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    public Task AddAsync(TEntity entity, CancellationToken cancellationToken = default)
        => Collection.InsertOneAsync(entity, cancellationToken: cancellationToken);

    /// <summary>
    /// It updates an entity in the Mongo Collection.
    /// </summary>
    /// <param name="entity">The entity.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The updated entity.</returns>
    public async Task<TEntity> UpdateAsync(TEntity entity, CancellationToken cancellationToken = default)
    {
        await MongoOptimisticConcurrency.ReplaceAsync<TEntity, TKey>(
            Collection,
            entity,
            Builders<TEntity>.Filter.Eq(candidate => candidate.Id, entity.Id),
            insertWhenMissing: false,
            cancellationToken);
        return entity;
    }

    /// <summary>
    /// It updates an entity in the Mongo Collection in async mode.
    /// </summary>
    /// <param name="entity">The entity.</param>
    /// <param name="predicate">The predicate.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The updated entity.</returns>
    public Task UpdateAsync(TEntity entity, Expression<Func<TEntity, bool>> predicate, CancellationToken cancellationToken = default)
        => MongoOptimisticConcurrency.ReplaceAsync<TEntity, TKey>(Collection, entity, predicate, insertWhenMissing: false, cancellationToken);

    /// <summary>
    /// It deletes an entity from the Mongo Collection in async mode.
    /// </summary>
    /// <param name="id">The ID of the entity to delete.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    public Task DeleteAsync(TKey id, CancellationToken cancellationToken = default)
        => Collection.DeleteOneAsync(Builders<TEntity>.Filter.Eq(e => e.Id, id), cancellationToken);

    public Task DeleteAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken cancellationToken = default)
        => Collection.DeleteOneAsync(predicate, cancellationToken);

    public Task<bool> ExistsAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken cancellationToken = default)
        => Collection.Find(predicate).AnyAsync(cancellationToken);

    public IQueryable<TEntity> GetAll()
        => Collection.AsQueryable();

    public IQueryable<TEntity> GetAllIncluding(params Expression<Func<TEntity, object>>[] propertySelectors)
        => GetAll();

    public List<TEntity> GetAllList()
        => [.. Collection.AsQueryable()];

    public async Task<List<TEntity>> GetAllListAsync(CancellationToken cancellationToken = default)
        => await Collection.AsQueryable().ToListAsync();

    public List<TEntity> GetAllList(Expression<Func<TEntity, bool>> predicate)
    {
        if (predicate == null)
        {
            return GetAllList();
        }

        return Collection.Find(predicate).ToList();
    }

    public async Task<List<TEntity>> GetAllListAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken cancellationToken = default)
    {
        if (predicate == null)
        {
            return await GetAllListAsync(cancellationToken);
        }

        return await Collection.Find(predicate).ToListAsync(cancellationToken);
    }

    public TEntity Get(TKey id)
        => Collection.Find(Builders<TEntity>.Filter.Eq(c => c.Id, id)).First();

    public TEntity Single(Expression<Func<TEntity, bool>> predicate)
        => Collection.Find(predicate).Single();

    public async Task<TEntity> SingleAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken cancellationToken = default)
    {
        var result = await Collection.FindAsync(predicate, cancellationToken: cancellationToken);
        return await result.SingleAsync(cancellationToken);
    }

    public TEntity FirstOrDefault(TKey id)
        => Collection.Find(Builders<TEntity>.Filter.Eq(c => c.Id, id)).FirstOrDefault()!;

    public async Task<TEntity?> FirstOrDefaultAsync(TKey id, CancellationToken cancellationToken = default)
    {
        var filter = Builders<TEntity>.Filter.Eq(c => c.Id, id);
        var result = await Collection.FindAsync(filter, cancellationToken: cancellationToken);
        return await result.FirstOrDefaultAsync(cancellationToken);
    }

    public TEntity FirstOrDefault(Expression<Func<TEntity, bool>> predicate)
        => Collection.Find(predicate).FirstOrDefault()!;

    public async Task<TEntity?> FirstOrDefaultAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken cancellationToken = default)
    {
        var result = await Collection.FindAsync(predicate, cancellationToken: cancellationToken);
        return await result.FirstOrDefaultAsync(cancellationToken);
    }

    public TEntity Load(TKey id)
        => FirstOrDefault(id);

    public TEntity Insert(TEntity entity)
    {
        Collection.InsertOne(entity);
        return entity;
    }

    public async Task<TEntity> InsertAsync(TEntity entity, CancellationToken cancellationToken = default)
    {
        await Collection.InsertOneAsync(entity, cancellationToken: cancellationToken);
        return entity;
    }

    public TKey InsertAndGetId(TEntity entity)
        => Insert(entity).Id;

    public async Task<TKey> InsertAndGetIdAsync(TEntity entity, CancellationToken cancellationToken = default)
        => (await InsertAsync(entity, cancellationToken)).Id;

    public TEntity InsertOrUpdate(TEntity entity)
    {
        MongoOptimisticConcurrency.Replace<TEntity, TKey>(
            Collection,
            entity,
            Builders<TEntity>.Filter.Eq(candidate => candidate.Id, entity.Id),
            insertWhenMissing: true,
            CancellationToken.None);
        return entity;
    }

    public async Task<TEntity> InsertOrUpdateAsync(TEntity entity, CancellationToken cancellationToken = default)
    {
        await MongoOptimisticConcurrency.ReplaceAsync<TEntity, TKey>(
            Collection,
            entity,
            Builders<TEntity>.Filter.Eq(candidate => candidate.Id, entity.Id),
            insertWhenMissing: true,
            cancellationToken);
        return entity;
    }

    public TKey InsertOrUpdateAndGetId(TEntity entity)
        => InsertOrUpdate(entity).Id;

    public async Task<TKey> InsertOrUpdateAndGetIdAsync(TEntity entity, CancellationToken cancellationToken = default)
        => (await InsertOrUpdateAsync(entity, cancellationToken)).Id;

    public TEntity Update(TEntity entity)
    {
        MongoOptimisticConcurrency.Replace<TEntity, TKey>(
            Collection,
            entity,
            Builders<TEntity>.Filter.Eq(candidate => candidate.Id, entity.Id),
            insertWhenMissing: false,
            CancellationToken.None);
        return entity;
    }

    public TEntity Update(TKey id, Action<TEntity> updateAction)
    {
        ArgumentNullException.ThrowIfNull(updateAction);

        TEntity entity = Get(id);
        updateAction(entity);
        return Update(entity);
    }

    public Task<TEntity> UpdateAsync(TKey id, Func<TEntity, Task> updateAction, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(updateAction);

        return UpdateByIdAsync(id, updateAction, cancellationToken);
    }

    private async Task<TEntity> UpdateByIdAsync(TKey id, Func<TEntity, Task> updateAction, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        TEntity entity = await GetAsync(id, cancellationToken);
        await updateAction(entity);
        return await UpdateAsync(entity, cancellationToken);
    }

    public void Delete(TEntity entity)
    {
        if (entity == null) throw new ArgumentNullException(nameof(entity));
        if (entity is IVersioned)
        {
            MongoOptimisticConcurrency.Delete<TEntity, TKey>(Collection, entity, CancellationToken.None);
            return;
        }

        Delete(entity.Id);
    }

    public Task DeleteAsync(TEntity entity, CancellationToken cancellationToken = default)
    {
        if (entity == null)
        {
            throw new ArgumentNullException(nameof(entity));
        }

        if (entity is IVersioned)
        {
            return MongoOptimisticConcurrency.DeleteAsync<TEntity, TKey>(Collection, entity, cancellationToken);
        }

        return DeleteAsync(entity.Id, cancellationToken);
    }

    public void Delete(TKey id)
    {
        if (id == null)
        {
            throw new ArgumentNullException(nameof(id));
        }

        Collection.DeleteOne(Builders<TEntity>.Filter.Eq(c => c.Id, id));
    }

    public void Delete(Expression<Func<TEntity, bool>> predicate)
    {
        ArgumentNullException.ThrowIfNull(predicate);

        Collection.DeleteMany(predicate);
    }

    public int Count()
        => (int)Collection.EstimatedDocumentCount();

    public async Task<int> CountAsync(CancellationToken cancellationToken = default)
        => (int)await Collection.EstimatedDocumentCountAsync(cancellationToken: cancellationToken);

    public int Count(Expression<Func<TEntity, bool>> predicate)
        => (int)Collection.CountDocuments(predicate);

    public async Task<int> CountAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken cancellationToken = default)
        => (int)await Collection.EstimatedDocumentCountAsync(cancellationToken: cancellationToken);

    public long LongCount()
        => Collection.EstimatedDocumentCount();

    public async Task<long> LongCountAsync(CancellationToken cancellationToken = default)
        => await Collection.EstimatedDocumentCountAsync(cancellationToken: cancellationToken);

    public long LongCount(Expression<Func<TEntity, bool>> predicate)
        => Collection.CountDocuments(predicate);

    public async Task<long> LongCountAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken cancellationToken = default)
        => await Collection.CountDocumentsAsync(predicate, cancellationToken: cancellationToken);

    Task<TEntity> IRepositoryOfEntity<TEntity, TKey>.UpdateAsync(TEntity entity, CancellationToken cancellationToken)
        => UpdateAsync(entity, cancellationToken);

    public async Task<TEntity> GetByIdAsync(TKey id, CancellationToken cancellationToken = default)
        => (await Collection.Find(Builders<TEntity>.Filter.Eq(e => e.Id, id)).SingleOrDefaultAsync(cancellationToken))!;
}