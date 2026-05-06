using Microsoft.EntityFrameworkCore;
using Store003Api.Domain.Entities;
using Store003Api.Domain.Repositories;

namespace Store003Api.Infrastructure.Persistence.Repositories;

public class BrandRepository : Repository<Brand>, IBrandRepository
{
    public BrandRepository(ApplicationDbContext dbContext) : base(dbContext)
    {
    }

    public async Task<bool> NameExistsAsync(string name, Guid? excludeId = null, CancellationToken cancellationToken = default)
    {
        return await DbContext.Brands.AsNoTracking()
            .AnyAsync(b => b.Name == name && (excludeId == null || b.Id != excludeId.Value), cancellationToken);
    }

    public async Task<bool> SlugExistsAsync(string slug, Guid? excludeId = null, CancellationToken cancellationToken = default)
    {
        return await DbContext.Brands.AsNoTracking()
            .AnyAsync(b => b.Slug == slug && (excludeId == null || b.Id != excludeId.Value), cancellationToken);
    }
}
