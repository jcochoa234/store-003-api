using NSubstitute;
using FluentAssertions;
using Store003Api.Application.Features.Categories.Commands.UpdateCategory;
using Store003Api.Domain.Entities;
using Store003Api.Domain.Repositories;

namespace Store003Api.UnitTests.Application.Features.Categories;

public class UpdateCategoryCommandHandlerTests
{
    private readonly ICategoryRepository _categoryRepository = Substitute.For<ICategoryRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly UpdateCategoryCommandHandler _sut;

    public UpdateCategoryCommandHandlerTests()
    {
        _sut = new UpdateCategoryCommandHandler(_categoryRepository, _unitOfWork);
    }

    [Fact]
    public async Task Handle_ShouldReturnSuccess_WhenCategoryExists()
    {
        // Arrange
        var category = Category.Create("Old Name", "Old Description");
        var command = new UpdateCategoryCommand(category.Id, "New Name", "New Description");
        _categoryRepository.GetByIdAsync(category.Id, Arg.Any<CancellationToken>()).Returns(category);

        // Act
        var result = await _sut.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_ShouldUpdateCategoryAndSave_WhenCategoryExists()
    {
        // Arrange
        var category = Category.Create("Old Name", "Old Description");
        var command = new UpdateCategoryCommand(category.Id, "New Name", "New Description");
        _categoryRepository.GetByIdAsync(category.Id, Arg.Any<CancellationToken>()).Returns(category);

        // Act
        await _sut.Handle(command, CancellationToken.None);

        // Assert
        _categoryRepository.Received(1).Update(Arg.Is<Category>(c => c.Name == "New Name"));
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldReturnNotFound_WhenCategoryDoesNotExist()
    {
        // Arrange
        var command = new UpdateCategoryCommand(Guid.NewGuid(), "Name", "Description");
        _categoryRepository.GetByIdAsync(command.Id, Arg.Any<CancellationToken>()).Returns((Category?)null);

        // Act
        var result = await _sut.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Error.Code.Should().Be("Category.NotFound");
    }

    [Fact]
    public async Task Handle_ShouldNotSave_WhenCategoryDoesNotExist()
    {
        // Arrange
        var command = new UpdateCategoryCommand(Guid.NewGuid(), "Name", "Description");
        _categoryRepository.GetByIdAsync(command.Id, Arg.Any<CancellationToken>()).Returns((Category?)null);

        // Act
        await _sut.Handle(command, CancellationToken.None);

        // Assert
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
