using FluentAssertions;
using Store003Api.Domain.Entities;
using Store003Api.Domain.Enums;

namespace Store003Api.UnitTests.Domain.Entities;

public class CategoryTests
{
    [Fact]
    public void Create_ShouldReturnCategory_WithCorrectProperties()
    {
        // Arrange
        var name = "Electronics";
        var description = "Electronic devices and accessories";

        // Act
        var category = Category.Create(name, description);

        // Assert
        category.Id.Should().NotBeEmpty();
        category.Name.Should().Be(name);
        category.Description.Should().Be(description);
        category.Status.Should().Be(StatusDataPolicy.Active);
        category.Products.Should().BeEmpty();
    }

    [Fact]
    public void Update_ShouldModify_NameAndDescription()
    {
        // Arrange
        var category = Category.Create("Old Name", "Old Description");

        // Act
        category.Update("New Name", "New Description");

        // Assert
        category.Name.Should().Be("New Name");
        category.Description.Should().Be("New Description");
    }

    [Fact]
    public void SoftDelete_ShouldSet_StatusToDeleted()
    {
        // Arrange
        var category = Category.Create("Test", "Test");

        // Act
        category.SoftDelete();

        // Assert
        category.Status.Should().Be(StatusDataPolicy.Deleted);
    }

    [Fact]
    public void Create_ShouldGenerateUniqueIds()
    {
        // Act
        var category1 = Category.Create("Cat1", "Desc1");
        var category2 = Category.Create("Cat2", "Desc2");

        // Assert
        category1.Id.Should().NotBe(category2.Id);
    }
}
