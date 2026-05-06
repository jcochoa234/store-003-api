using NSubstitute;
using FluentAssertions;
using Store003Api.Application.Features.Products.Commands.UpdateProduct;
using Store003Api.Domain.Entities;
using Store003Api.Domain.Repositories;

namespace Store003Api.UnitTests.Application.Features.Products;

public class UpdateProductCommandHandlerTests
{
    private readonly IProductRepository _productRepository = Substitute.For<IProductRepository>();
    private readonly ICategoryRepository _categoryRepository = Substitute.For<ICategoryRepository>();
    private readonly IBrandRepository _brandRepository = Substitute.For<IBrandRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly UpdateProductCommandHandler _sut;

    public UpdateProductCommandHandlerTests()
    {
        _sut = new UpdateProductCommandHandler(_productRepository, _categoryRepository, _brandRepository, _unitOfWork);
    }

    [Fact]
    public async Task Handle_ShouldReturnSuccess_WhenProductAndCategoryExist()
    {
        // Arrange
        var categoryId = Guid.NewGuid();
        var product = Product.Create("Old Name", 10m, categoryId);
        var category = Category.Create("Electronics", "Devices");
        var command = new UpdateProductCommand(product.Id, "New Name", 20m, categoryId);

        _productRepository.GetByIdAsync(product.Id, Arg.Any<CancellationToken>()).Returns(product);
        _categoryRepository.GetByIdAsync(categoryId, Arg.Any<CancellationToken>()).Returns(category);

        // Act
        var result = await _sut.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_ShouldUpdateProductAndSave_WhenProductAndCategoryExist()
    {
        // Arrange
        var categoryId = Guid.NewGuid();
        var product = Product.Create("Old Name", 10m, categoryId);
        var category = Category.Create("Electronics", "Devices");
        var command = new UpdateProductCommand(product.Id, "New Name", 20m, categoryId);

        _productRepository.GetByIdAsync(product.Id, Arg.Any<CancellationToken>()).Returns(product);
        _categoryRepository.GetByIdAsync(categoryId, Arg.Any<CancellationToken>()).Returns(category);

        // Act
        await _sut.Handle(command, CancellationToken.None);

        // Assert
        _productRepository.Received(1).Update(Arg.Is<Product>(p => p.Name == "New Name" && p.Price == 20m));
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldReturnNotFound_WhenProductDoesNotExist()
    {
        // Arrange
        var command = new UpdateProductCommand(Guid.NewGuid(), "Name", 10m, Guid.NewGuid());
        _productRepository.GetByIdAsync(command.Id, Arg.Any<CancellationToken>()).Returns((Product?)null);

        // Act
        var result = await _sut.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Error.Code.Should().Be("Product.NotFound");
    }

    [Fact]
    public async Task Handle_ShouldReturnNotFound_WhenCategoryDoesNotExist()
    {
        // Arrange
        var categoryId = Guid.NewGuid();
        var product = Product.Create("Name", 10m, categoryId);
        var command = new UpdateProductCommand(product.Id, "New Name", 20m, Guid.NewGuid());

        _productRepository.GetByIdAsync(product.Id, Arg.Any<CancellationToken>()).Returns(product);
        _categoryRepository.GetByIdAsync(command.CategoryId, Arg.Any<CancellationToken>()).Returns((Category?)null);

        // Act
        var result = await _sut.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Error.Code.Should().Be("Category.NotFound");
    }

    [Fact]
    public async Task Handle_ShouldNotSave_WhenProductDoesNotExist()
    {
        // Arrange
        var command = new UpdateProductCommand(Guid.NewGuid(), "Name", 10m, Guid.NewGuid());
        _productRepository.GetByIdAsync(command.Id, Arg.Any<CancellationToken>()).Returns((Product?)null);

        // Act
        await _sut.Handle(command, CancellationToken.None);

        // Assert
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
