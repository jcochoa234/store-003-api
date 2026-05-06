using Store003Api.Application.Mediator;
using Store003Api.Domain.Enums;
using Store003Api.Domain.Primitives;

namespace Store003Api.Application.Features.Brands.Commands.UpdateBrand;

public record UpdateBrandCommand(Guid Id, string Name, string Slug, string? Description, StatusDataPolicy Status) : IRequest<Result<Unit>>;
