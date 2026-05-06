using FluentAssertions;
using Store003Api.Application.Features.Categories.Commands.CreateCategory;

namespace Store003Api.UnitTests.Application.Features.Categories;

public class CreateCategoryCommandValidatorTests
{
    private readonly CreateCategoryCommandValidator _validator = new();

    [Fact]
    public void Validate_ShouldPass_WhenCommandIsValid()
    {
        // Arrange
        var command = new CreateCategoryCommand("Electronics", "Electronic devices");

        // Act
        var result = _validator.Validate(command);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_ShouldPass_WhenDescriptionIsEmpty()
    {
        // Arrange
        var command = new CreateCategoryCommand("Electronics", string.Empty);

        // Act
        var result = _validator.Validate(command);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Validate_ShouldFail_WhenNameIsEmpty(string name)
    {
        // Arrange
        var command = new CreateCategoryCommand(name, "Some description");

        // Act
        var result = _validator.Validate(command);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(CreateCategoryCommand.Name));
    }

    [Fact]
    public void Validate_ShouldFail_WhenNameExceeds150Characters()
    {
        // Arrange
        var command = new CreateCategoryCommand(new string('x', 151), "Description");

        // Act
        var result = _validator.Validate(command);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(CreateCategoryCommand.Name));
    }

    [Fact]
    public void Validate_ShouldFail_WhenDescriptionExceeds500Characters()
    {
        // Arrange
        var command = new CreateCategoryCommand("Electronics", new string('x', 501));

        // Act
        var result = _validator.Validate(command);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(CreateCategoryCommand.Description));
    }
}
