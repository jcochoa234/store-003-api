using Store003Api.Domain.Enums;

namespace Store003Api.Application.Features.Brands.DTOs;

public record BrandDto(
    Guid Id,
    string Name,
    string Slug,
    string? Description,
    StatusDataPolicy Status
);
