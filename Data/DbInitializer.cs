using ECommerceTrainingApi.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ECommerceTrainingApi.Data;

public static class DbInitializer
{
    public static async Task SeedAsync(AppDbContext dbContext)
    {
        await dbContext.Database.EnsureCreatedAsync();

        if (await dbContext.Products.AnyAsync())
        {
            return;
        }

        var electronics = new Category
        {
            Name = "Electronics",
            Description = "Devices and technology accessories"
        };
        var office = new Category
        {
            Name = "Office",
            Description = "Products for productive workspaces"
        };
        var home = new Category
        {
            Name = "Home",
            Description = "Useful products for the home"
        };
        var fitness = new Category
        {
            Name = "Fitness",
            Description = "Training and wellness products"
        };

        dbContext.Categories.AddRange(electronics, office, home, fitness);
        await dbContext.SaveChangesAsync();

        var laptopStand = new Product
        {
            Sku = "OFF-LAP-STAND-01",
            Name = "Aluminum Laptop Stand",
            Description = "Adjustable ergonomic stand for laptops up to 17 inches.",
            Price = 49.99m,
            StockQuantity = 35,
            ProductCategories =
            {
                new ProductCategory { CategoryId = office.Id },
                new ProductCategory { CategoryId = electronics.Id }
            }
        };

        var keyboard = new Product
        {
            Sku = "ELEC-KBD-75-01",
            Name = "Wireless Mechanical Keyboard",
            Description = "Compact 75-percent keyboard with Bluetooth and USB-C.",
            Price = 89.00m,
            StockQuantity = 20,
            ProductCategories =
            {
                new ProductCategory { CategoryId = office.Id },
                new ProductCategory { CategoryId = electronics.Id }
            }
        };

        var bottle = new Product
        {
            Sku = "FIT-BTL-750-01",
            Name = "Insulated Water Bottle",
            Description = "750 ml stainless-steel bottle.",
            Price = 24.50m,
            StockQuantity = 60,
            ProductCategories =
            {
                new ProductCategory { CategoryId = fitness.Id },
                new ProductCategory { CategoryId = home.Id }
            }
        };

        var deskLamp = new Product
        {
            Sku = "HOME-LAMP-LED-01",
            Name = "LED Desk Lamp",
            Description = "Dimmable desk lamp with USB charging port.",
            Price = 39.95m,
            StockQuantity = 28,
            ProductCategories =
            {
                new ProductCategory { CategoryId = office.Id },
                new ProductCategory { CategoryId = home.Id }
            }
        };

        var resistanceBands = new Product
        {
            Sku = "FIT-BAND-SET-01",
            Name = "Resistance Band Set",
            Description = "Five resistance levels with handles and travel pouch.",
            Price = 29.99m,
            StockQuantity = 45,
            ProductCategories =
            {
                new ProductCategory { CategoryId = fitness.Id }
            }
        };

        dbContext.Products.AddRange(laptopStand, keyboard, bottle, deskLamp, resistanceBands);
        await dbContext.SaveChangesAsync();

        var customer = new Customer
        {
            FirstName = "Ava",
            LastName = "Johnson",
            Email = "ava.johnson@example.com",
            Phone = "+1-630-555-0101",
            Addresses =
            {
                new Address
                {
                    Label = "Home",
                    Line1 = "100 Main Street",
                    City = "Naperville",
                    StateOrProvince = "IL",
                    PostalCode = "60540",
                    CountryCode = "US",
                    IsDefault = true
                }
            }
        };

        var secondCustomer = new Customer
        {
            FirstName = "Noah",
            LastName = "Williams",
            Email = "noah.williams@example.com",
            Phone = "+1-312-555-0199"
        };

        dbContext.Customers.AddRange(customer, secondCustomer);
        await dbContext.SaveChangesAsync();

        var seededOrder = new Order
        {
            OrderNumber = "ORD-DEMO-1001",
            CustomerId = customer.Id,
            Status = OrderStatus.Paid,
            OrderedAtUtc = DateTimeOffset.UtcNow.AddDays(-2),
            Items =
            {
                new OrderItem
                {
                    ProductId = laptopStand.Id,
                    Quantity = 1,
                    UnitPrice = laptopStand.Price
                },
                new OrderItem
                {
                    ProductId = bottle.Id,
                    Quantity = 2,
                    UnitPrice = bottle.Price
                }
            }
        };
        seededOrder.TotalAmount = seededOrder.Items.Sum(x => x.LineTotal);
        laptopStand.StockQuantity -= 1;
        bottle.StockQuantity -= 2;

        dbContext.Orders.Add(seededOrder);
        await dbContext.SaveChangesAsync();
    }
}
