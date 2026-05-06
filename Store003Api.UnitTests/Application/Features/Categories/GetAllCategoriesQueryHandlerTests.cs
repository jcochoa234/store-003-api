using NSubstitute;
using FluentAssertions;
using Store003Api.Application.Features.Categories.Queries.GetAllCategories;
using Store003Api.Domain.Entities;
using Store003Api.Domain.Repositories;
using Store003Api.Domain.Primitives;

namespace Store003Api.UnitTests.Application.Features.Categories;

public class GetAllCategoriesQueryHandlerTests
{
    private readonly IRepository<Category> _categoryRepository = Substitute.For<IRepository<Category>>();
    private readonly GetAllCategoriesQueryHandler _sut;

    public GetAllCategoriesQueryHandlerTests()
    {
        _sut = new GetAllCategoriesQueryHandler(_categoryRepository);
    }

    [Fact]
    public async Task Handle_ShouldReturnPagedResponse_WithMappedDtos()
    {
        // Arrange
        var categories = new List<Category>
        {
            Category.Create("Electronics", "Devices"),
            Category.Create("Books", "All books")
        };
        _categoryRepository
            .GetPagedAsync(1, 10, Arg.Any<CancellationToken>())
            .Returns((categories, 2));

        var query = new GetAllCategoriesQuery(1, 10);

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
    public async Task Handle_ShouldReturnEmptyPage_WhenNoCategories()
    {
        // Arrange
        _categoryRepository
            .GetPagedAsync(1, 10, Arg.Any<CancellationToken>())
            .Returns((new List<Category>(), 0));

        var query = new GetAllCategoriesQuery(1, 10);

        // Act
        var result = await _sut.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Items.Should().BeEmpty();
        result.Value.TotalCount.Should().Be(0);
    }

    [Fact]
    public async Task Handle_ShouldMapCategoryFieldsCorrectly()
    {
        // Arrange
        var category = Category.Create("Electronics", "Electronic devices");
        _categoryRepository
            .GetPagedAsync(1, 10, Arg.Any<CancellationToken>())
            .Returns((new List<Category> { category }, 1));

        var query = new GetAllCategoriesQuery(1, 10);

        // Act
        var result = await _sut.Handle(query, CancellationToken.None);

        // Assert
        var dto = result.Value.Items.Single();
        dto.Id.Should().Be(category.Id);
        dto.Name.Should().Be("Electronics");
        dto.Description.Should().Be("Electronic devices");
    }
}
