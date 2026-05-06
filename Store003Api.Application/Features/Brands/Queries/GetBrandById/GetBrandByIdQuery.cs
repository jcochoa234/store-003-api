using Store003Api.Application.Features.Brands.DTOs;
using Store003Api.Application.Mediator;
using Store003Api.Domain.Primitives;

namespace Store003Api.Application.Features.Brands.Queries.GetBrandById;

public record GetBrandByIdQuery(Guid Id) : IRequest<Result<BrandDto>>;
