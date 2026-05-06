using Store003Api.Application.Mediator;
using Store003Api.Application.Features.Products.DTOs;

using Store003Api.Domain.Primitives;

namespace Store003Api.Application.Features.Products.Queries.GetProductById;

public record GetProductByIdQuery(Guid Id) : IRequest<Result<ProductDto>>;
