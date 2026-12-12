using EduLedger.Domain.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;
using System.Linq.Dynamic.Core;
using System.Linq.Expressions;

namespace EduLedger.Infrastructure.Data;

public abstract class Repository<TAggregateRoot, TKey> : IRepository<TAggregateRoot, TKey>, IDisposable
    where TAggregateRoot : class, IAggregateRoot<TKey>
    where TKey : IComparable
{
    protected readonly ApplicationDbContext _dbContext;
    private readonly DbSet<TAggregateRoot> _dbSet;

    public Repository(ApplicationDbContext context)
    {
        _dbContext = context;
        _dbSet = _dbContext.Set<TAggregateRoot>();
    }

    public virtual async Task AddAsync(TAggregateRoot entity, CancellationToken cancellationToken)
    {
        await _dbSet.AddAsync(entity, cancellationToken);
    }

    public virtual async Task RemoveAsync(TKey id, CancellationToken cancellationToken)
    {
        var entityToDelete = await _dbSet.FindAsync([id], cancellationToken);
        if (entityToDelete is not null)
            await RemoveAsync(entityToDelete, cancellationToken);
    }

    public virtual async Task RemoveAsync(TAggregateRoot entityToDelete, CancellationToken cancellationToken)
    {
        await Task.Run(() =>
        {
            if (_dbContext.Entry(entityToDelete).State == EntityState.Detached)
            {
                _dbSet.Attach(entityToDelete);
            }
            _dbSet.Remove(entityToDelete);
        }, cancellationToken);
    }

    public virtual async Task RemoveAsync(Expression<Func<TAggregateRoot, bool>>? filter, CancellationToken cancellationToken)
    {
        await Task.Run(() =>
        {
            _dbSet.RemoveRange(_dbSet.Where(filter ?? (e => true)));
        }, cancellationToken);
    }

    public virtual async Task EditAsync(TAggregateRoot entityToUpdate, CancellationToken cancellationToken)
    {
        await Task.Run(() =>
        {
            _dbSet.Attach(entityToUpdate);
            _dbContext.Entry(entityToUpdate).State = EntityState.Modified;
        }, cancellationToken);
    }

    public virtual async Task<TAggregateRoot?> GetByIdAsync(TKey id, CancellationToken cancellationToken)
    {
        return await _dbSet.FindAsync([id], cancellationToken);
    }

    public virtual async Task<int> GetCountAsync(Expression<Func<TAggregateRoot, bool>>? filter = null, CancellationToken cancellationToken = default)
    {
        IQueryable<TAggregateRoot> query = _dbSet;
        return filter is not null
            ? await query.CountAsync(filter, cancellationToken)
            : await query.CountAsync(cancellationToken);
    }

    public virtual int GetCount(Expression<Func<TAggregateRoot, bool>>? filter = null)
    {
        IQueryable<TAggregateRoot> query = _dbSet;
        return filter is not null ? query.Count(filter) : query.Count();
    }

    public virtual async Task<IList<TAggregateRoot>> GetAsync(Expression<Func<TAggregateRoot, bool>> filter,
        Func<IQueryable<TAggregateRoot>, IIncludableQueryable<TAggregateRoot, object>>? include = null, CancellationToken cancellationToken = default)
    {
        IQueryable<TAggregateRoot> query = _dbSet;
        if (filter != null) query = query.Where(filter);
        if (include != null) query = include(query);
        return await query.ToListAsync(cancellationToken);
    }

    public virtual async Task<IList<TAggregateRoot>> GetAllAsync(CancellationToken cancellationToken)
    {
        return await _dbSet.ToListAsync(cancellationToken);
    }

    public virtual async Task<(IList<TAggregateRoot> data, int total, int totalDisplay)> GetAsync(
        Expression<Func<TAggregateRoot, bool>>? filter = null,
        Func<IQueryable<TAggregateRoot>, IOrderedQueryable<TAggregateRoot>>? orderBy = null,
        Func<IQueryable<TAggregateRoot>, IIncludableQueryable<TAggregateRoot, object>>? include = null,
        int pageIndex = 1,
        int pageSize = 10,
        bool isTrackingOff = false,
        CancellationToken cancellationToken = default)
    {
        IQueryable<TAggregateRoot> query = _dbSet;
        var total = query.Count();
        var totalDisplay = total;

        if (filter != null)
        {
            query = query.Where(filter);
            totalDisplay = query.Count();
        }

        if (include != null) query = include(query);

        IQueryable<TAggregateRoot> result = orderBy != null
            ? orderBy(query).Skip((pageIndex - 1) * pageSize).Take(pageSize)
            : query.Skip((pageIndex - 1) * pageSize).Take(pageSize);

        var data = isTrackingOff
            ? await result.AsNoTracking().ToListAsync(cancellationToken)
            : await result.ToListAsync(cancellationToken);

        return (data, total, totalDisplay);
    }

    public virtual async Task<(IList<TAggregateRoot> data, int total, int totalDisplay)> GetDynamicAsync(
        Expression<Func<TAggregateRoot, bool>>? filter = null,
        string? orderBy = null,
        Func<IQueryable<TAggregateRoot>, IIncludableQueryable<TAggregateRoot, object>>? include = null,
        int pageIndex = 1,
        int pageSize = 10,
        bool isTrackingOff = false,
        CancellationToken cancellationToken = default)
    {
        IQueryable<TAggregateRoot> query = _dbSet;
        var total = query.Count();
        var totalDisplay = total;

        if (filter is not null)
        {
            query = query.Where(filter);
            totalDisplay = query.Count();
        }

        if (include is not null) query = include(query);

        IQueryable<TAggregateRoot> result = orderBy is not null
            ? query.OrderBy(orderBy).Skip((pageIndex - 1) * pageSize).Take(pageSize)
            : query.Skip((pageIndex - 1) * pageSize).Take(pageSize);

        var data = isTrackingOff
            ? await result.AsNoTracking().ToListAsync(cancellationToken)
            : await result.ToListAsync(cancellationToken);

        return (data, total, totalDisplay);
    }

    public virtual async Task<IList<TAggregateRoot>> GetAsync(
        Expression<Func<TAggregateRoot, bool>>? filter = null,
        Func<IQueryable<TAggregateRoot>, IOrderedQueryable<TAggregateRoot>>? orderBy = null,
        Func<IQueryable<TAggregateRoot>, IIncludableQueryable<TAggregateRoot, object>>? include = null,
        bool isTrackingOff = false,
        CancellationToken cancellationToken = default)
    {
        IQueryable<TAggregateRoot> query = _dbSet;
        if (filter != null) query = query.Where(filter);
        if (include != null) query = include(query);

        IQueryable<TAggregateRoot> result = orderBy != null ? orderBy(query) : query;
        return isTrackingOff
            ? await result.AsNoTracking().ToListAsync(cancellationToken)
            : await result.ToListAsync(cancellationToken);
    }

    public virtual async Task<IList<TAggregateRoot>> GetDynamicAsync(
        Expression<Func<TAggregateRoot, bool>>? filter = null,
        string? orderBy = null,
        Func<IQueryable<TAggregateRoot>, IIncludableQueryable<TAggregateRoot, object>>? include = null,
        bool isTrackingOff = false,
        CancellationToken cancellationToken = default)
    {
        IQueryable<TAggregateRoot> query = _dbSet;
        if (filter != null) query = query.Where(filter);
        if (include != null) query = include(query);

        IQueryable<TAggregateRoot> result = orderBy != null ? query.OrderBy(orderBy) : query;
        return isTrackingOff
            ? await result.AsNoTracking().ToListAsync(cancellationToken)
            : await result.ToListAsync(cancellationToken);
    }

    public virtual void Add(TAggregateRoot entity) => _dbSet.Add(entity);

    public virtual void Remove(TKey id)
    {
        var entityToDelete = _dbSet.Find(id);
        if (entityToDelete is not null) Remove(entityToDelete);
    }

    public virtual void Update(TAggregateRoot entity) => _dbSet.Update(entity);

    public virtual void Remove(TAggregateRoot entityToDelete)
    {
        if (_dbContext.Entry(entityToDelete).State == EntityState.Detached)
        {
            _dbSet.Attach(entityToDelete);
        }
        _dbSet.Remove(entityToDelete);
    }

    public virtual void Remove(Expression<Func<TAggregateRoot, bool>> filter)
    {
        _dbSet.RemoveRange(_dbSet.Where(filter));
    }

    public virtual void Edit(TAggregateRoot entityToUpdate)
    {
        if (!_dbSet.Local.Any(x => Equals(x.Id, entityToUpdate.Id)))
        {
            _dbSet.Attach(entityToUpdate);
            _dbContext.Entry(entityToUpdate).State = EntityState.Modified;
        }
    }

    public virtual IList<TAggregateRoot> Get(Expression<Func<TAggregateRoot, bool>>? filter,
        Func<IQueryable<TAggregateRoot>, IIncludableQueryable<TAggregateRoot, object>>? include = null)
    {
        IQueryable<TAggregateRoot> query = _dbSet;
        if (filter != null) query = query.Where(filter);
        if (include != null) query = include(query);
        return query.ToList();
    }

    public virtual IList<TAggregateRoot> GetAll() => _dbSet.ToList();

    public virtual TAggregateRoot GetById(TKey id) => _dbSet.Find(id)!;

    public virtual (IList<TAggregateRoot> data, int total, int totalDisplay) Get(
        Expression<Func<TAggregateRoot, bool>>? filter = null,
        Func<IQueryable<TAggregateRoot>, IOrderedQueryable<TAggregateRoot>>? orderBy = null,
        Func<IQueryable<TAggregateRoot>, IIncludableQueryable<TAggregateRoot, object>>? include = null,
        int pageIndex = 1, int pageSize = 10, bool isTrackingOff = false)
    {
        IQueryable<TAggregateRoot> query = _dbSet;
        var total = query.Count();
        var totalDisplay = total;

        if (filter != null)
        {
            query = query.Where(filter);
            totalDisplay = query.Count();
        }

        if (include != null) query = include(query);

        IQueryable<TAggregateRoot> result = orderBy != null
            ? orderBy(query).Skip((pageIndex - 1) * pageSize).Take(pageSize)
            : query.Skip((pageIndex - 1) * pageSize).Take(pageSize);

        var data = isTrackingOff ? result.AsNoTracking().ToList() : result.ToList();
        return (data, total, totalDisplay);
    }

    public virtual (IList<TAggregateRoot> data, int total, int totalDisplay) GetDynamic(
        Expression<Func<TAggregateRoot, bool>>? filter = null,
        string? orderBy = null,
        Func<IQueryable<TAggregateRoot>, IIncludableQueryable<TAggregateRoot, object>>? include = null,
        int pageIndex = 1, int pageSize = 10, bool isTrackingOff = false)
    {
        IQueryable<TAggregateRoot> query = _dbSet;
        var total = query.Count();
        var totalDisplay = total;

        if (filter != null)
        {
            query = query.Where(filter);
            totalDisplay = query.Count();
        }

        if (include != null) query = include(query);

        IQueryable<TAggregateRoot> result = orderBy != null
            ? query.OrderBy(orderBy).Skip((pageIndex - 1) * pageSize).Take(pageSize)
            : query.Skip((pageIndex - 1) * pageSize).Take(pageSize);

        var data = isTrackingOff ? result.AsNoTracking().ToList() : result.ToList();
        return (data, total, totalDisplay);
    }

    public virtual IList<TAggregateRoot> Get(Expression<Func<TAggregateRoot, bool>>? filter = null,
        Func<IQueryable<TAggregateRoot>, IOrderedQueryable<TAggregateRoot>>? orderBy = null,
        Func<IQueryable<TAggregateRoot>, IIncludableQueryable<TAggregateRoot, object>>? include = null,
        bool isTrackingOff = false)
    {
        IQueryable<TAggregateRoot> query = _dbSet;
        if (filter != null) query = query.Where(filter);
        if (include != null) query = include(query);
        IQueryable<TAggregateRoot> result = orderBy != null ? orderBy(query) : query;
        return isTrackingOff ? result.AsNoTracking().ToList() : result.ToList();
    }

    public virtual IList<TAggregateRoot> GetDynamic(Expression<Func<TAggregateRoot, bool>>? filter = null,
        string? orderBy = null,
        Func<IQueryable<TAggregateRoot>, IIncludableQueryable<TAggregateRoot, object>>? include = null,
        bool isTrackingOff = false)
    {
        IQueryable<TAggregateRoot> query = _dbSet;
        if (filter != null) query = query.Where(filter);
        if (include != null) query = include(query);
        IQueryable<TAggregateRoot> result = orderBy != null ? query.OrderBy(orderBy) : query;
        return isTrackingOff ? result.AsNoTracking().ToList() : result.ToList();
    }

    public async Task<IEnumerable<TResult>> GetAsync<TResult>(Expression<Func<TAggregateRoot, TResult>>? selector,
        Expression<Func<TAggregateRoot, bool>>? predicate = null,
        Func<IQueryable<TAggregateRoot>, IOrderedQueryable<TAggregateRoot>>? orderBy = null,
        Func<IQueryable<TAggregateRoot>, IIncludableQueryable<TAggregateRoot, object>>? include = null,
        bool disableTracking = true,
        CancellationToken cancellationToken = default) where TResult : class
    {
        var query = _dbSet.AsQueryable();
        if (disableTracking) query = query.AsNoTracking();
        if (include is not null) query = include(query);
        if (predicate is not null) query = query.Where(predicate);
        return orderBy is not null
            ? await orderBy(query).Select(selector!).ToListAsync(cancellationToken)
            : await query.Select(selector!).ToListAsync(cancellationToken);
    }

    public async Task<TResult> SingleOrDefaultAsync<TResult>(Expression<Func<TAggregateRoot, TResult>>? selector,
        Expression<Func<TAggregateRoot, bool>>? predicate = null,
        Func<IQueryable<TAggregateRoot>, IOrderedQueryable<TAggregateRoot>>? orderBy = null,
        Func<IQueryable<TAggregateRoot>, IIncludableQueryable<TAggregateRoot, object>>? include = null,
        bool disableTracking = true,
        CancellationToken cancellationToken = default)
    {
        var query = _dbSet.AsQueryable();
        if (disableTracking) query = query.AsNoTracking();
        if (include is not null) query = include(query);
        if (predicate is not null) query = query.Where(predicate);
        return (orderBy is not null
            ? await orderBy(query).Select(selector!).FirstOrDefaultAsync(cancellationToken)
            : await query.Select(selector!).FirstOrDefaultAsync(cancellationToken))!;
    }

    public void Dispose()
    {
        _dbContext.Dispose();
    }
}