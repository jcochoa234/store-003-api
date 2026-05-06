using Store003Api.Domain.Entities;

namespace Store003Api.Application.Features.Categories.DTOs;

public static class CategoryMappings
{
    public static CategoryDto ToDto(this Category category)
    {
        return new CategoryDto(
            category.Id,
            category.Name,
            category.Description,
            category.Status
        );
    }
}
