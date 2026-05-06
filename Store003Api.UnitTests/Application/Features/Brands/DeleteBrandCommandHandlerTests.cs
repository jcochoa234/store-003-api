using FluentAssertions;
using NSubstitute;
using Store003Api.Application.Features.Brands.Commands.DeleteBrand;
using Store003Api.Domain.Entities;
using Store003Api.Domain.Enums;
using Store003Api.Domain.Repositories;

namespace Store003Api.UnitTests.Application.Features.Brands;

public class DeleteBrandCommandHandlerTests
{
    private readonly IBrandRepository _brandRepository = Substitute.For<IBrandRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly DeleteBrandCommandHandler _sut;

    public DeleteBrandCommandHandlerTests()
    {
        _sut = new DeleteBrandCommandHandler(_brandRepository, _unitOfWork);
    }

    [Fact]
    public async Task Handle_ShouldReturnSuccess_WhenBrandExists()
    {
        // Arrange
        var brand = Brand.Create("Nike", "nike");
        _brandRepository.GetByIdAsync(brand.Id, Arg.Any<CancellationToken>()).Returns(brand);

        // Act
        var result = await _sut.Handle(new DeleteBrandCommand(brand.Id), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_ShouldReturnNotFound_WhenBrandDoesNotExist()
    {
        // Arrange
        _brandRepository.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns((Brand?)null);

        // Act
        var result = await _sut.Handle(new DeleteBrandCommand(Guid.NewGuid()), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Error.Code.Should().Be("Brand.NotFound");
    }

    [Fact]
    public async Task Handle_ShouldSoftDeleteBrand()
    {
        // Arrange
        var brand = Brand.Create("Nike", "nike");
        _brandRepository.GetByIdAsync(brand.Id, Arg.Any<CancellationToken>()).Returns(brand);

        // Act
        await _sut.Handle(new DeleteBrandCommand(brand.Id), CancellationToken.None);

        // Assert
        brand.Status.Should().Be(StatusDataPolicy.Deleted);
    }
}
