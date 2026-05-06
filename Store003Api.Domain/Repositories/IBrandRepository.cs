using Store003Api.Domain.Entities;

namespace Store003Api.Domain.Repositories;

public interface IBrandRepository : IRepository<Brand>
{
    Task<bool> NameExistsAsync(string name, Guid? excludeId = null, CancellationToken cancellationToken = default);
    Task<bool> SlugExistsAsync(string slug, Guid? excludeId = null, CancellationToken cancellationToken = default);
}
