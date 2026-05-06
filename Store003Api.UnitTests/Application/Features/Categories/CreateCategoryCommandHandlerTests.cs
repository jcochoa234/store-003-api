using NSubstitute;
using FluentAssertions;
using Store003Api.Application.Features.Categories.Commands.CreateCategory;
using Store003Api.Domain.Entities;
using Store003Api.Domain.Repositories;

namespace Store003Api.UnitTests.Application.Features.Categories;

public class CreateCategoryCommandHandlerTests
{
    private readonly ICategoryRepository _categoryRepository = Substitute.For<ICategoryRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly CreateCategoryCommandHandler _sut;

    public CreateCategoryCommandHandlerTests()
    {
        _sut = new CreateCategoryCommandHandler(_categoryRepository, _unitOfWork);
    }

    [Fact]
    public async Task Handle_ShouldReturnSuccess_WithNewCategoryId()
    {
        // Arrange
        var command = new CreateCategoryCommand("Electronics", "Electronic devices");

        // Act
        var result = await _sut.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeEmpty();
    }

    [Fact]
    public async Task Handle_ShouldCallAddAsync_Once()
    {
        // Arrange
        var command = new CreateCategoryCommand("Electronics", "Electronic devices");

        // Act
        await _sut.Handle(command, CancellationToken.None);

        // Assert
        await _categoryRepository.Received(1).AddAsync(
            Arg.Is<Category>(c => c.Name == command.Name && c.Description == command.Description),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldCallSaveChanges_Once()
    {
        // Arrange
        var command = new CreateCategoryCommand("Electronics", "Electronic devices");

        // Act
        await _sut.Handle(command, CancellationToken.None);

        // Assert
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
