using Store003Api.Application.Mediator;
using Store003Api.Domain.Entities;
using Store003Api.Domain.Enums;
using Store003Api.Domain.Primitives;
using Store003Api.Domain.Repositories;

namespace Store003Api.Application.Features.Products.Commands.CreateProduct;

public class CreateProductCommandHandler : IRequestHandler<CreateProductCommand, Result<Guid>>
{
    private readonly IProductRepository _productRepository;
    private readonly IBrandRepository _brandRepository;
    private readonly IUnitOfWork _unitOfWork;

    public CreateProductCommandHandler(IProductRepository productRepository, IBrandRepository brandRepository, IUnitOfWork unitOfWork)
    {
        _productRepository = productRepository;
        _brandRepository = brandRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<Guid>> Handle(CreateProductCommand request, CancellationToken cancellationToken)
    {
        if (request.BrandId.HasValue)
        {
            var brand = await _brandRepository.GetByIdAsync(request.BrandId.Value, cancellationToken);
            if (brand is null || brand.Status != StatusDataPolicy.Active)
                return Result.Failure<Guid>(Error.NotFound("Brand.NotFound", "The specified brand was not found or is not active."));
        }

        var product = Product.Create(request.Name, request.Price, request.CategoryId, request.BrandId);
        await _productRepository.AddAsync(product, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(product.Id);
    }
}
