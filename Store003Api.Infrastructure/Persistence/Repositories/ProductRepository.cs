using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Store003Api.Domain.Entities;
using Store003Api.Domain.Repositories;

namespace Store003Api.Infrastructure.Persistence.Repositories;

public class ProductRepository : Repository<Product>, IProductRepository
{
    public ProductRepository(ApplicationDbContext dbContext) : base(dbContext)
    {
    }

    public async Task<Product?> GetByIdWithBrandAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await DbContext.Products.AsNoTracking()
            .Include(p => p.Brand)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
    }

    public async Task<(IEnumerable<Product> Items, int TotalCount)> GetPagedWithBrandAsync(
        int page, int pageSize,
        Expression<Func<Product, bool>>? predicate,
        Func<IQueryable<Product>, IOrderedQueryable<Product>>? orderBy,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Product> query = DbContext.Products.AsNoTracking().Include(p => p.Brand);
        if (predicate != null) query = query.Where(predicate);
        if (orderBy != null) query = orderBy(query);
        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        return (items, totalCount);
    }
}
