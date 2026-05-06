using Store003Api.Domain.Entities;

namespace Store003Api.Application.Features.Products.DTOs;

public static class ProductMappings
{
    public static ProductDto ToDto(this Product product)
    {
        return new ProductDto(
            product.Id,
            product.Name,
            product.Price,
            product.CategoryId,
            product.Status,
            product.BrandId,
            product.Brand?.Name
        );
    }
}
