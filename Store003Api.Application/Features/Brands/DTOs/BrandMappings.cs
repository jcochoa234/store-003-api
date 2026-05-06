using Store003Api.Domain.Entities;

namespace Store003Api.Application.Features.Brands.DTOs;

public static class BrandMappings
{
    public static BrandDto ToDto(this Brand brand)
    {
        return new BrandDto(
            brand.Id,
            brand.Name,
            brand.Slug,
            brand.Description,
            brand.Status
        );
    }
}
