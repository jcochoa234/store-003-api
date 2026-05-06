using FluentAssertions;
using NSubstitute;
using Store003Api.Application.Features.Brands.Commands.UpdateBrand;
using Store003Api.Domain.Entities;
using Store003Api.Domain.Enums;
using Store003Api.Domain.Repositories;

namespace Store003Api.UnitTests.Application.Features.Brands;

public class UpdateBrandCommandHandlerTests
{
    private readonly IBrandRepository _brandRepository = Substitute.For<IBrandRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly UpdateBrandCommandHandler _sut;

    public UpdateBrandCommandHandlerTests()
    {
        _sut = new UpdateBrandCommandHandler(_brandRepository, _unitOfWork);
    }

    [Fact]
    public async Task Handle_ShouldReturnSuccess_WhenBrandExists()
    {
        // Arrange
        var brand = Brand.Create("Nike", "nike");
        _brandRepository.GetByIdAsync(brand.Id, Arg.Any<CancellationToken>()).Returns(brand);
        _brandRepository.NameExistsAsync(Arg.Any<string>(), Arg.Any<Guid?>(), Arg.Any<CancellationToken>()).Returns(false);
        _brandRepository.SlugExistsAsync(Arg.Any<string>(), Arg.Any<Guid?>(), Arg.Any<CancellationToken>()).Returns(false);

        var command = new UpdateBrandCommand(brand.Id, "Nike Updated", "nike-updated", "New desc", StatusDataPolicy.Active);

        // Act
        var result = await _sut.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_ShouldReturnNotFound_WhenBrandDoesNotExist()
    {
        // Arrange
        _brandRepository.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns((Brand?)null);

        var command = new UpdateBrandCommand(Guid.NewGuid(), "Nike", "nike", null, StatusDataPolicy.Active);

        // Act
        var result = await _sut.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Error.Code.Should().Be("Brand.NotFound");
    }

    [Fact]
    public async Task Handle_ShouldReturnConflict_WhenNameAlreadyUsedByAnotherBrand()
    {
        // Arrange
        var brand = Brand.Create("Nike", "nike");
        _brandRepository.GetByIdAsync(brand.Id, Arg.Any<CancellationToken>()).Returns(brand);
        _brandRepository.NameExistsAsync("Adidas", brand.Id, Arg.Any<CancellationToken>()).Returns(true);

        var command = new UpdateBrandCommand(brand.Id, "Adidas", "adidas", null, StatusDataPolicy.Active);

        // Act
        var result = await _sut.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Error.Code.Should().Be("Brand.NameConflict");
    }
}
