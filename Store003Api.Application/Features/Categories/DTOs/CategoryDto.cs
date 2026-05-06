using Store003Api.Domain.Enums;

namespace Store003Api.Application.Features.Categories.DTOs;

public record CategoryDto(
    Guid Id,
    string Name,
    string Description,
    StatusDataPolicy Status
);
