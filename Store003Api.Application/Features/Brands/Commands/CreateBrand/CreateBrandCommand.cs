using Store003Api.Application.Mediator;
using Store003Api.Domain.Primitives;

namespace Store003Api.Application.Features.Brands.Commands.CreateBrand;

public record CreateBrandCommand(string Name, string Slug, string? Description) : IRequest<Result<Guid>>;
