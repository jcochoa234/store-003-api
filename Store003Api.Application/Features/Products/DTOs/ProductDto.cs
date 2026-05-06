using Store003Api.Domain.Enums;

namespace Store003Api.Application.Features.Products.DTOs;

public record ProductDto(
    Guid Id,
    string Name,
    decimal Price,
    Guid CategoryId,
    StatusDataPolicy Status,
    Guid? BrandId,
    string? BrandName
);
