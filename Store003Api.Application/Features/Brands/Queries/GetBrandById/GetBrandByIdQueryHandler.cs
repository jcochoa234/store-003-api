using Store003Api.Application.Features.Brands.DTOs;
using Store003Api.Application.Mediator;
using Store003Api.Domain.Primitives;
using Store003Api.Domain.Repositories;

namespace Store003Api.Application.Features.Brands.Queries.GetBrandById;

public class GetBrandByIdQueryHandler : IRequestHandler<GetBrandByIdQuery, Result<BrandDto>>
{
    private readonly IBrandRepository _brandRepository;

    public GetBrandByIdQueryHandler(IBrandRepository brandRepository)
    {
        _brandRepository = brandRepository;
    }

    public async Task<Result<BrandDto>> Handle(GetBrandByIdQuery request, CancellationToken cancellationToken)
    {
        var brand = await _brandRepository.GetByIdAsync(request.Id, cancellationToken);
        if (brand is null)
            return Result.Failure<BrandDto>(Error.NotFound("Brand.NotFound", $"The brand with Id {request.Id} was not found."));

        return Result.Success(brand.ToDto());
    }
}
