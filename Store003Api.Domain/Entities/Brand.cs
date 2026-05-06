using Store003Api.Domain.Enums;
using Store003Api.Domain.Primitives;

namespace Store003Api.Domain.Entities;

public sealed class Brand : AggregateRoot
{
    public string Name { get; private set; }
    public string Slug { get; private set; }
    public string? Description { get; private set; }

    public IReadOnlyCollection<Product> Products => _products.AsReadOnly();
    private readonly List<Product> _products = new();

    private Brand(Guid id, string name, string slug, string? description) : base(id)
    {
        Name = name;
        Slug = slug;
        Description = description;
    }

    public static Brand Create(string name, string slug, string? description = null)
    {
        return new Brand(Guid.NewGuid(), name, slug, description);
    }

    public void Update(string name, string slug, string? description, StatusDataPolicy status)
    {
        Name = name;
        Slug = slug;
        Description = description;
        Status = status;
    }
}
