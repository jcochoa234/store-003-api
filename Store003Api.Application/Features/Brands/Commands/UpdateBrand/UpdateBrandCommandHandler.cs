using Store003Api.Application.Mediator;
using Store003Api.Domain.Primitives;
using Store003Api.Domain.Repositories;

namespace Store003Api.Application.Features.Brands.Commands.UpdateBrand;

public class UpdateBrandCommandHandler : IRequestHandler<UpdateBrandCommand, Result<Unit>>
{
    private readonly IBrandRepository _brandRepository;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateBrandCommandHandler(IBrandRepository brandRepository, IUnitOfWork unitOfWork)
    {
        _brandRepository = brandRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<Unit>> Handle(UpdateBrandCommand request, CancellationToken cancellationToken)
    {
        var brand = await _brandRepository.GetByIdAsync(request.Id, cancellationToken);
        if (brand is null)
            return Result.Failure<Unit>(Error.NotFound("Brand.NotFound", "The brand with the specified ID was not found."));

        if (await _brandRepository.NameExistsAsync(request.Name, excludeId: request.Id, cancellationToken: cancellationToken))
            return Result.Failure<Unit>(Error.Conflict("Brand.NameConflict", $"A brand with name '{request.Name}' already exists."));

        if (await _brandRepository.SlugExistsAsync(request.Slug, excludeId: request.Id, cancellationToken: cancellationToken))
            return Result.Failure<Unit>(Error.Conflict("Brand.SlugConflict", $"A brand with slug '{request.Slug}' already exists."));

        brand.Update(request.Name, request.Slug, request.Description, request.Status);

        _brandRepository.Update(brand);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(Unit.Value);
    }
}
