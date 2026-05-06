using Store003Api.Application.Mediator;
using Store003Api.Domain.Entities;
using Store003Api.Domain.Primitives;
using Store003Api.Domain.Repositories;

namespace Store003Api.Application.Features.Brands.Commands.CreateBrand;

public class CreateBrandCommandHandler : IRequestHandler<CreateBrandCommand, Result<Guid>>
{
    private readonly IBrandRepository _brandRepository;
    private readonly IUnitOfWork _unitOfWork;

    public CreateBrandCommandHandler(IBrandRepository brandRepository, IUnitOfWork unitOfWork)
    {
        _brandRepository = brandRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<Guid>> Handle(CreateBrandCommand request, CancellationToken cancellationToken)
    {
        if (await _brandRepository.NameExistsAsync(request.Name, cancellationToken: cancellationToken))
            return Result.Failure<Guid>(Error.Conflict("Brand.NameConflict", $"A brand with name '{request.Name}' already exists."));

        if (await _brandRepository.SlugExistsAsync(request.Slug, cancellationToken: cancellationToken))
            return Result.Failure<Guid>(Error.Conflict("Brand.SlugConflict", $"A brand with slug '{request.Slug}' already exists."));

        var brand = Brand.Create(request.Name, request.Slug, request.Description);
        await _brandRepository.AddAsync(brand, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(brand.Id);
    }
}
