using FluentAssertions;
using NSubstitute;
using Store003Api.Application.Features.Products.Commands.CreateProduct;
using Store003Api.Domain.Entities;
using Store003Api.Domain.Enums;
using Store003Api.Domain.Repositories;

namespace Store003Api.UnitTests.Application.Features.Products;

public class CreateProductCommandHandlerTests
{
    private readonly IProductRepository _productRepository = Substitute.For<IProductRepository>();
    private readonly IBrandRepository _brandRepository = Substitute.For<IBrandRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly CreateProductCommandHandler _sut;

    public CreateProductCommandHandlerTests()
    {
        _sut = new CreateProductCommandHandler(_productRepository, _brandRepository, _unitOfWork);
    }

    [Fact]
    public async Task Handle_ShouldReturnSuccess_WithNewProductId()
    {
        // Arrange
        var command = new CreateProductCommand("Test Product", 9.99m, Guid.NewGuid());

        // Act
        var result = await _sut.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeEmpty();
    }

    [Fact]
    public async Task Handle_ShouldCallAddAsync_Once()
    {
        // Arrange
        var command = new CreateProductCommand("Test Product", 9.99m, Guid.NewGuid());

        // Act
        await _sut.Handle(command, CancellationToken.None);

        // Assert
        await _productRepository.Received(1).AddAsync(
            Arg.Is<Product>(p => p.Name == command.Name && p.Price == command.Price),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldCallSaveChanges_Once()
    {
        // Arrange
        var command = new CreateProductCommand("Test Product", 9.99m, Guid.NewGuid());

        // Act
        await _sut.Handle(command, CancellationToken.None);

        // Assert
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldReturnNotFound_WhenBrandIdProvidedButBrandNotFound()
    {
        // Arrange
        var brandId = Guid.NewGuid();
        _brandRepository.GetByIdAsync(brandId, Arg.Any<CancellationToken>()).Returns((Brand?)null);

        var command = new CreateProductCommand("Test Product", 9.99m, Guid.NewGuid(), brandId);

        // Act
        var result = await _sut.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Error.Code.Should().Be("Brand.NotFound");
    }

    [Fact]
    public async Task Handle_ShouldReturnNotFound_WhenBrandIsNotActive()
    {
        // Arrange
        var brand = Brand.Create("Nike", "nike");
        brand.SoftDelete();
        _brandRepository.GetByIdAsync(brand.Id, Arg.Any<CancellationToken>()).Returns(brand);

        var command = new CreateProductCommand("Test Product", 9.99m, Guid.NewGuid(), brand.Id);

        // Act
        var result = await _sut.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Error.Code.Should().Be("Brand.NotFound");
    }
}
