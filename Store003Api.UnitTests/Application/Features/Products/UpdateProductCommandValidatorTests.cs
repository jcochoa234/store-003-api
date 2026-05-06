using FluentAssertions;
using Store003Api.Application.Features.Products.Commands.UpdateProduct;

namespace Store003Api.UnitTests.Application.Features.Products;

public class UpdateProductCommandValidatorTests
{
    private readonly UpdateProductCommandValidator _validator = new();

    [Fact]
    public void Validate_ShouldPass_WhenCommandIsValid()
    {
        // Arrange
        var command = new UpdateProductCommand(Guid.NewGuid(), "Valid Product", 9.99m, Guid.NewGuid());

        // Act
        var result = _validator.Validate(command);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_ShouldFail_WhenIdIsEmpty()
    {
        // Arrange
        var command = new UpdateProductCommand(Guid.Empty, "Product", 9.99m, Guid.NewGuid());

        // Act
        var result = _validator.Validate(command);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(UpdateProductCommand.Id));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Validate_ShouldFail_WhenNameIsEmpty(string name)
    {
        // Arrange
        var command = new UpdateProductCommand(Guid.NewGuid(), name, 9.99m, Guid.NewGuid());

        // Act
        var result = _validator.Validate(command);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(UpdateProductCommand.Name));
    }

    [Fact]
    public void Validate_ShouldFail_WhenNameExceeds150Characters()
    {
        // Arrange
        var command = new UpdateProductCommand(Guid.NewGuid(), new string('x', 151), 9.99m, Guid.NewGuid());

        // Act
        var result = _validator.Validate(command);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(UpdateProductCommand.Name));
    }

    [Fact]
    public void Validate_ShouldFail_WhenPriceIsNegative()
    {
        // Arrange
        var command = new UpdateProductCommand(Guid.NewGuid(), "Product", -0.01m, Guid.NewGuid());

        // Act
        var result = _validator.Validate(command);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(UpdateProductCommand.Price));
    }

    [Fact]
    public void Validate_ShouldFail_WhenCategoryIdIsEmpty()
    {
        // Arrange
        var command = new UpdateProductCommand(Guid.NewGuid(), "Product", 9.99m, Guid.Empty);

        // Act
        var result = _validator.Validate(command);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(UpdateProductCommand.CategoryId));
    }
}
