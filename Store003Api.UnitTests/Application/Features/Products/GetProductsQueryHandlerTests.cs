using NSubstitute;
using FluentAssertions;
using Store003Api.Application.Features.Products.Queries.GetProducts;
using Store003Api.Domain.Entities;
using Store003Api.Domain.Repositories;

namespace Store003Api.UnitTests.Application.Features.Products;

public class GetProductsQueryHandlerTests
{
    private readonly IProductRepository _productRepository = Substitute.For<IProductRepository>();
    private readonly GetProductsQueryHandler _sut;

    public GetProductsQueryHandlerTests()
    {
        _sut = new GetProductsQueryHandler(_productRepository);
    }

    [Fact]
    public async Task Handle_ShouldReturnPagedResponse_WithMappedDtos()
    {
        // Arrange
        var categoryId = Guid.NewGuid();
        var products = new List<Product>
        {
            Product.Create("Laptop", 999m, categoryId),
            Product.Create("Phone", 499m, categoryId)
        };
        _productRepository
            .GetPagedWithBrandAsync(1, 10, Arg.Any<System.Linq.Expressions.Expression<Func<Product, bool>>>(), Arg.Any<Func<IQueryable<Product>, IOrderedQueryable<Product>>>(), Arg.Any<CancellationToken>())
            .Returns((products, 2));

        var query = new GetProductsQuery(1, 10);

        // Act
        var result = await _sut.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Items.Should().HaveCount(2);
        result.Value.TotalCount.Should().Be(2);
        result.Value.Page.Should().Be(1);
        result.Value.PageSize.Should().Be(10);
    }

    [Fact]
    public async Task Handle_ShouldReturnEmptyPage_WhenNoProducts()
    {
        // Arrange
        _productRepository
            .GetPagedWithBrandAsync(1, 10, Arg.Any<System.Linq.Expressions.Expression<Func<Product, bool>>>(), Arg.Any<Func<IQueryable<Product>, IOrderedQueryable<Product>>>(), Arg.Any<CancellationToken>())
            .Returns((new List<Product>(), 0));

        var query = new GetProductsQuery(1, 10);

        // Act
        var result = await _sut.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Items.Should().BeEmpty();
        result.Value.TotalCount.Should().Be(0);
    }

    [Fact]
    public async Task Handle_ShouldMapProductFieldsCorrectly()
    {
        // Arrange
        var categoryId = Guid.NewGuid();
        var product = Product.Create("Laptop", 999m, categoryId);
        _productRepository
            .GetPagedWithBrandAsync(1, 10, Arg.Any<System.Linq.Expressions.Expression<Func<Product, bool>>>(), Arg.Any<Func<IQueryable<Product>, IOrderedQueryable<Product>>>(), Arg.Any<CancellationToken>())
            .Returns((new List<Product> { product }, 1));

        var query = new GetProductsQuery(1, 10);

        // Act
        var result = await _sut.Handle(query, CancellationToken.None);

        // Assert
        var dto = result.Value.Items.Single();
        dto.Id.Should().Be(product.Id);
        dto.Name.Should().Be("Laptop");
        dto.Price.Should().Be(999m);
        dto.CategoryId.Should().Be(categoryId);
    }
}
