using NSubstitute;
using FluentAssertions;
using Store003Api.Application.Features.Products.Queries.GetProductById;
using Store003Api.Domain.Entities;
using Store003Api.Domain.Repositories;

namespace Store003Api.UnitTests.Application.Features.Products;

public class GetProductByIdQueryHandlerTests
{
    private readonly IProductRepository _productRepository = Substitute.For<IProductRepository>();
    private readonly GetProductByIdQueryHandler _sut;

    public GetProductByIdQueryHandlerTests()
    {
        _sut = new GetProductByIdQueryHandler(_productRepository);
    }

    [Fact]
    public async Task Handle_ShouldReturnProductDto_WhenProductExists()
    {
        // Arrange
        var categoryId = Guid.NewGuid();
        var product = Product.Create("Laptop", 999m, categoryId);
        _productRepository.GetByIdWithBrandAsync(product.Id, Arg.Any<CancellationToken>()).Returns(product);

        var query = new GetProductByIdQuery(product.Id);

        // Act
        var result = await _sut.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Id.Should().Be(product.Id);
        result.Value.Name.Should().Be("Laptop");
        result.Value.Price.Should().Be(999m);
        result.Value.CategoryId.Should().Be(categoryId);
    }

    [Fact]
    public async Task Handle_ShouldReturnNotFound_WhenProductDoesNotExist()
    {
        // Arrange
        var productId = Guid.NewGuid();
        _productRepository.GetByIdWithBrandAsync(productId, Arg.Any<CancellationToken>()).Returns((Product?)null);

        var query = new GetProductByIdQuery(productId);

        // Act
        var result = await _sut.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Error.Code.Should().Be("Product.NotFound");
    }
}
