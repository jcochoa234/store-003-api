using FluentAssertions;
using Store003Api.Domain.Entities;
using Store003Api.Domain.Entities.Events;
using Store003Api.Domain.Enums;

namespace Store003Api.UnitTests.Domain.Entities;

public class ProductTests
{
    [Fact]
    public void Create_ShouldReturnProduct_WithCorrectProperties()
    {
        // Arrange
        var name = "Test Product";
        var price = 9.99m;
        var categoryId = Guid.NewGuid();

        // Act
        var product = Product.Create(name, price, categoryId);

        // Assert
        product.Id.Should().NotBeEmpty();
        product.Name.Should().Be(name);
        product.Price.Should().Be(price);
        product.CategoryId.Should().Be(categoryId);
        product.Status.Should().Be(StatusDataPolicy.Active);
    }

    [Fact]
    public void Create_ShouldRaise_ProductCreatedDomainEvent()
    {
        // Act
        var product = Product.Create("Test", 10m, Guid.NewGuid());

        // Assert
        product.GetDomainEvents().Should().ContainSingle()
            .Which.Should().BeOfType<ProductCreatedDomainEvent>()
            .Which.ProductId.Should().Be(product.Id);
    }

    [Fact]
    public void Update_ShouldModify_NamePriceAndCategory()
    {
        // Arrange
        var product = Product.Create("Old Name", 5m, Guid.NewGuid());
        var newName = "New Name";
        var newPrice = 15m;
        var newCategoryId = Guid.NewGuid();

        // Act
        product.Update(newName, newPrice, newCategoryId);

        // Assert
        product.Name.Should().Be(newName);
        product.Price.Should().Be(newPrice);
        product.CategoryId.Should().Be(newCategoryId);
    }

    [Fact]
    public void UpdatePrice_ShouldThrow_WhenPriceIsNegative()
    {
        // Arrange
        var product = Product.Create("Test", 10m, Guid.NewGuid());

        // Act
        var act = () => product.UpdatePrice(-1m);

        // Assert
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void SoftDelete_ShouldSet_StatusToDeleted()
    {
        // Arrange
        var product = Product.Create("Test", 10m, Guid.NewGuid());

        // Act
        product.SoftDelete();

        // Assert
        product.Status.Should().Be(StatusDataPolicy.Deleted);
    }
}
