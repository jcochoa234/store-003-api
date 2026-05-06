using Store003Api.Application.Mediator;
using Store003Api.Application.Features.Products.DTOs;
using Store003Api.Domain.Primitives;

namespace Store003Api.Application.Features.Products.Queries.GetProducts;

public record GetProductsQuery(int Page = 1, int PageSize = 10, string? Search = null, string? SortField = null, string? SortOrder = null, string? Status = null, string? CategoryId = null, decimal? MinPrice = null, decimal? MaxPrice = null, string? BrandId = null) : IRequest<Result<PagedResponse<ProductDto>>>;
