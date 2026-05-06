using Store003Api.Application.Features.Products.DTOs;
using Store003Api.Application.Mediator;
using Store003Api.Domain.Primitives;
using Store003Api.Domain.Repositories;

namespace Store003Api.Application.Features.Products.Queries.GetProductById;

public class GetProductByIdQueryHandler : IRequestHandler<GetProductByIdQuery, Result<ProductDto>>
{
    private readonly IProductRepository _productRepository;

    public GetProductByIdQueryHandler(IProductRepository productRepository)
    {
        _productRepository = productRepository;
    }

    public async Task<Result<ProductDto>> Handle(GetProductByIdQuery request, CancellationToken cancellationToken)
    {
        var product = await _productRepository.GetByIdWithBrandAsync(request.Id, cancellationToken);
        if (product is null)
            return Result.Failure<ProductDto>(new Error("Product.NotFound", $"The product with Id {request.Id} was not found."));

        return Result.Success(product.ToDto());
    }
}
