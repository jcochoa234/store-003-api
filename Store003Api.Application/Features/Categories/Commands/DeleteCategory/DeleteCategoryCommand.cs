using Store003Api.Application.Mediator;
using Store003Api.Domain.Primitives;

namespace Store003Api.Application.Features.Categories.Commands.DeleteCategory;

public record DeleteCategoryCommand(Guid Id) : IRequest<Result<Unit>>;
