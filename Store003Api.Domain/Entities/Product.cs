using Store003Api.Domain.Primitives;

namespace Store003Api.Domain.Entities;

public sealed class Product : AggregateRoot
{
    public string Name { get; private set; }
    public decimal Price { get; private set; }
    public Guid CategoryId { get; private set; }
    public Category? Category { get; private set; }

    private Product(Guid id, string name, decimal price, Guid categoryId) : base(id)
    {
        Name = name;
        Price = price;
        CategoryId = categoryId;
    }

    public static Product Create(string name, decimal price, Guid categoryId)
    {
        var product = new Product(Guid.NewGuid(), name, price, categoryId);
        product.RaiseDomainEvent(new Events.ProductCreatedDomainEvent(product.Id));
        return product;
    }

    public void UpdatePrice(decimal newPrice)
    {
        if (newPrice < 0) throw new ArgumentException("Price cannot be negative.");
        Price = newPrice;
    }

    public void Update(string name, decimal price, Guid categoryId)
    {
        Name = name;
        UpdatePrice(price);
        CategoryId = categoryId;
    }
}
