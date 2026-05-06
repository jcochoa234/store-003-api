using Store003Api.Domain.Primitives;

namespace Store003Api.Domain.Entities;

public sealed class Category : AggregateRoot
{
    public string Name { get; private set; }
    public string Description { get; private set; }

    public IReadOnlyCollection<Product> Products => _products.AsReadOnly();
    private readonly List<Product> _products = new();

    private Category(Guid id, string name, string description) : base(id)
    {
        Name = name;
        Description = description;
    }

    public static Category Create(string name, string description)
    {
        return new Category(Guid.NewGuid(), name, description);
    }

    public void Update(string name, string description)
    {
        Name = name;
        Description = description;
    }
}
