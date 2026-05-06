using FluentAssertions;
using Store003Api.Application.Features.Products.Queries.GetProducts;

namespace Store003Api.UnitTests.Application.Features.Products;

public class GetProductsQueryValidatorTests
{
    private readonly GetProductsQueryValidator _validator = new();

    [Fact]
    public void Validate_ShouldPass_WhenQueryIsValid()
    {
        // Arrange
        var query = new GetProductsQuery(1, 10);

        // Act
        var result = _validator.Validate(query);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Validate_ShouldFail_WhenPageIsLessThanOne(int page)
    {
        // Arrange
        var query = new GetProductsQuery(page, 10);

        // Act
        var result = _validator.Validate(query);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(GetProductsQuery.Page));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Validate_ShouldFail_WhenPageSizeIsLessThanOne(int pageSize)
    {
        // Arrange
        var query = new GetProductsQuery(1, pageSize);

        // Act
        var result = _validator.Validate(query);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(GetProductsQuery.PageSize));
    }

    [Fact]
    public void Validate_ShouldFail_WhenPageSizeExceeds100()
    {
        // Arrange
        var query = new GetProductsQuery(1, 101);

        // Act
        var result = _validator.Validate(query);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(GetProductsQuery.PageSize));
    }

    [Fact]
    public void Validate_ShouldPass_WhenPageSizeIsExactly100()
    {
        // Arrange
        var query = new GetProductsQuery(1, 100);

        // Act
        var result = _validator.Validate(query);

        // Assert
        result.IsValid.Should().BeTrue();
    }
}
