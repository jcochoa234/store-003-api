using FluentAssertions;
using NSubstitute;
using Store003Api.Application.Features.Brands.Commands.CreateBrand;
using Store003Api.Domain.Entities;
using Store003Api.Domain.Repositories;

namespace Store003Api.UnitTests.Application.Features.Brands;

public class CreateBrandCommandHandlerTests
{
    private readonly IBrandRepository _brandRepository = Substitute.For<IBrandRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly CreateBrandCommandHandler _sut;

    public CreateBrandCommandHandlerTests()
    {
        _sut = new CreateBrandCommandHandler(_brandRepository, _unitOfWork);
    }

    [Fact]
    public async Task Handle_ShouldReturnSuccess_WithNewBrandId()
    {
        // Arrange
        _brandRepository.NameExistsAsync(Arg.Any<string>(), Arg.Any<Guid?>(), Arg.Any<CancellationToken>()).Returns(false);
        _brandRepository.SlugExistsAsync(Arg.Any<string>(), Arg.Any<Guid?>(), Arg.Any<CancellationToken>()).Returns(false);

        var command = new CreateBrandCommand("Nike", "nike", "Sportswear brand");

        // Act
        var result = await _sut.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeEmpty();
    }

    [Fact]
    public async Task Handle_ShouldReturnConflict_WhenNameAlreadyExists()
    {
        // Arrange
        _brandRepository.NameExistsAsync("Nike", null, Arg.Any<CancellationToken>()).Returns(true);

        var command = new CreateBrandCommand("Nike", "nike", null);

        // Act
        var result = await _sut.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Error.Code.Should().Be("Brand.NameConflict");
    }

    [Fact]
    public async Task Handle_ShouldReturnConflict_WhenSlugAlreadyExists()
    {
        // Arrange
        _brandRepository.NameExistsAsync(Arg.Any<string>(), Arg.Any<Guid?>(), Arg.Any<CancellationToken>()).Returns(false);
        _brandRepository.SlugExistsAsync("nike", null, Arg.Any<CancellationToken>()).Returns(true);

        var command = new CreateBrandCommand("Nike", "nike", null);

        // Act
        var result = await _sut.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Error.Code.Should().Be("Brand.SlugConflict");
    }

    [Fact]
    public async Task Handle_ShouldCallAddAsync_Once()
    {
        // Arrange
        _brandRepository.NameExistsAsync(Arg.Any<string>(), Arg.Any<Guid?>(), Arg.Any<CancellationToken>()).Returns(false);
        _brandRepository.SlugExistsAsync(Arg.Any<string>(), Arg.Any<Guid?>(), Arg.Any<CancellationToken>()).Returns(false);

        var command = new CreateBrandCommand("Nike", "nike", null);

        // Act
        await _sut.Handle(command, CancellationToken.None);

        // Assert
        await _brandRepository.Received(1).AddAsync(
            Arg.Is<Brand>(b => b.Name == command.Name && b.Slug == command.Slug),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldCallSaveChanges_Once()
    {
        // Arrange
        _brandRepository.NameExistsAsync(Arg.Any<string>(), Arg.Any<Guid?>(), Arg.Any<CancellationToken>()).Returns(false);
        _brandRepository.SlugExistsAsync(Arg.Any<string>(), Arg.Any<Guid?>(), Arg.Any<CancellationToken>()).Returns(false);

        var command = new CreateBrandCommand("Nike", "nike", null);

        // Act
        await _sut.Handle(command, CancellationToken.None);

        // Assert
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
