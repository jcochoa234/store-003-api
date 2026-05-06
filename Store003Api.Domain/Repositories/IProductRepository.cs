using System.Linq.Expressions;
using Store003Api.Domain.Entities;

namespace Store003Api.Domain.Repositories;

public interface IProductRepository : IRepository<Product>
{
    Task<Product?> GetByIdWithBrandAsync(Guid id, CancellationToken cancellationToken = default);
    Task<(IEnumerable<Product> Items, int TotalCount)> GetPagedWithBrandAsync(
        int page, int pageSize,
        Expression<Func<Product, bool>>? predicate,
        Func<IQueryable<Product>, IOrderedQueryable<Product>>? orderBy,
        CancellationToken cancellationToken = default);
}
