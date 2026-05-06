using Microsoft.EntityFrameworkCore;
using Store003Api.Domain.Entities;
using Store003Api.Domain.Repositories;

namespace Store003Api.Infrastructure.Persistence.Repositories;

public class ProductRepository : Repository<Product>, IProductRepository
{
    public ProductRepository(ApplicationDbContext dbContext) : base(dbContext)
    {
    }
}
