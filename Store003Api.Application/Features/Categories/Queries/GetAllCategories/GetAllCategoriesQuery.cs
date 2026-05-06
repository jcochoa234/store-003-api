using Store003Api.Application.Mediator;
using Store003Api.Application.Features.Categories.DTOs;
using Store003Api.Domain.Primitives;

namespace Store003Api.Application.Features.Categories.Queries.GetAllCategories;

public record GetAllCategoriesQuery(int Page = 1, int PageSize = 10, string? Search = null, string? SortField = null, string? SortOrder = null, string? Status = null) : IRequest<Result<PagedResponse<CategoryDto>>>;
