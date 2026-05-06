using FluentAssertions;
using Store003Api.Application.Features.Brands.Commands.CreateBrand;

namespace Store003Api.UnitTests.Application.Features.Brands;

public class CreateBrandCommandValidatorTests
{
    private readonly CreateBrandCommandValidator _sut = new();

    [Fact]
    public void Validate_ShouldPass_WhenCommandIsValid()
    {
        var command = new CreateBrandCommand("Nike", "nike", "Sportswear brand");
        var result = _sut.Validate(command);
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_ShouldFail_WhenNameIsEmpty()
    {
        var command = new CreateBrandCommand("", "nike", null);
        var result = _sut.Validate(command);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Name");
    }

    [Fact]
    public void Validate_ShouldFail_WhenSlugIsEmpty()
    {
        var command = new CreateBrandCommand("Nike", "", null);
        var result = _sut.Validate(command);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Slug");
    }

    [Theory]
    [InlineData("Nike")]
    [InlineData("NIKE")]
    [InlineData("nike brand")]
    [InlineData("nike_brand")]
    public void Validate_ShouldFail_WhenSlugFormatIsInvalid(string invalidSlug)
    {
        var command = new CreateBrandCommand("Nike", invalidSlug, null);
        var result = _sut.Validate(command);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Slug");
    }

    [Theory]
    [InlineData("nike")]
    [InlineData("nike-brand")]
    [InlineData("nike-brand-2024")]
    public void Validate_ShouldPass_WhenSlugFormatIsValid(string validSlug)
    {
        var command = new CreateBrandCommand("Nike", validSlug, null);
        var result = _sut.Validate(command);
        result.Errors.Should().NotContain(e => e.PropertyName == "Slug");
    }

    [Fact]
    public void Validate_ShouldFail_WhenDescriptionExceeds500Chars()
    {
        var command = new CreateBrandCommand("Nike", "nike", new string('a', 501));
        var result = _sut.Validate(command);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Description");
    }
}
