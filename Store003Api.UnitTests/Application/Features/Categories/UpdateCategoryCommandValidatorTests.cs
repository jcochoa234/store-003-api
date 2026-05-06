using FluentAssertions;
using Store003Api.Application.Features.Categories.Commands.UpdateCategory;

namespace Store003Api.UnitTests.Application.Features.Categories;

public class UpdateCategoryCommandValidatorTests
{
    private readonly UpdateCategoryCommandValidator _validator = new();

    [Fact]
    public void Validate_ShouldPass_WhenCommandIsValid()
    {
        // Arrange
        var command = new UpdateCategoryCommand(Guid.NewGuid(), "Electronics", "Electronic devices");

        // Act
        var result = _validator.Validate(command);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_ShouldFail_WhenIdIsEmpty()
    {
        // Arrange
        var command = new UpdateCategoryCommand(Guid.Empty, "Electronics", "Description");

        // Act
        var result = _validator.Validate(command);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(UpdateCategoryCommand.Id));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Validate_ShouldFail_WhenNameIsEmpty(string name)
    {
        // Arrange
        var command = new UpdateCategoryCommand(Guid.NewGuid(), name, "Description");

        // Act
        var result = _validator.Validate(command);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(UpdateCategoryCommand.Name));
    }

    [Fact]
    public void Validate_ShouldFail_WhenNameExceeds150Characters()
    {
        // Arrange
        var command = new UpdateCategoryCommand(Guid.NewGuid(), new string('x', 151), "Description");

        // Act
        var result = _validator.Validate(command);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(UpdateCategoryCommand.Name));
    }

    [Fact]
    public void Validate_ShouldFail_WhenDescriptionExceeds500Characters()
    {
        // Arrange
        var command = new UpdateCategoryCommand(Guid.NewGuid(), "Electronics", new string('x', 501));

        // Act
        var result = _validator.Validate(command);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(UpdateCategoryCommand.Description));
    }
}
