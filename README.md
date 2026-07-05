# E-Commerce Training API — .NET 10 and Azure App Service

A single-project ASP.NET Core Web API intended for junior-developer training. It demonstrates professional REST API design, dependency injection, Entity Framework Core, validation, business rules, relationship mapping, Swagger/OpenAPI, health checks, and Azure App Service deployment—without paying for a database.

## Important persistence warning

This project deliberately uses `Microsoft.EntityFrameworkCore.InMemory` to keep the lab inexpensive and easy to reset. It is **not a production database**.

- Data disappears whenever the application process restarts, redeploys, recycles, or moves to another App Service worker.
- Multiple App Service instances would each have their own unrelated in-memory data.
- Relational behaviors such as database-enforced foreign keys, transactions, raw SQL, and true unique constraints are not fully represented.
- Keep the App Service at one instance for this lab.

The application performs several uniqueness and relationship checks in the service layer, but those checks do not turn the provider into a production-grade relational database.

## Technology stack

- .NET 10 SDK
- ASP.NET Core controller-based REST API
- Entity Framework Core 10 InMemory provider
- Swashbuckle Swagger UI
- Azure App Service on Linux
- One `.csproj` project—no microservices and no multi-project solution

## Project structure

```text
ECommerceTrainingApi/
├── Contracts/                  Request/response DTOs and query models
│   ├── Categories/
│   ├── Common/
│   ├── Customers/
│   ├── Orders/
│   └── Products/
├── Controllers/                HTTP routing and status-code behavior
├── Data/                       EF Core DbContext and seed data
├── Domain/Entities/            Persistent domain entities
├── Infrastructure/             ProblemDetails exception handling
├── Mappings/                   Explicit entity-to-DTO mapping
├── Services/                   Application logic and data access
├── Properties/                 Local launch profiles
├── scripts/                    Azure deployment and cleanup scripts
├── ECommerceTrainingApi.http   Ready-to-run API requests
├── ECommerceTrainingApi.sln    One-project Visual Studio solution
├── TRAINING-LAB.md             Instructor-led lesson plan and exercises
├── Program.cs                  Composition root and middleware pipeline
└── ECommerceTrainingApi.csproj Single .NET project/module
```

## Relationship examples

| Relationship | Example | Implementation |
|---|---|---|
| One-to-many | Customer → Addresses | `Customer.Addresses` and `Address.CustomerId` |
| One-to-many | Customer → Orders | `Customer.Orders` and `Order.CustomerId` |
| One-to-many | Order → OrderItems | `Order.Items` and `OrderItem.OrderId` |
| Many-to-one | OrderItem → Product | Many order items can reference one product |
| Many-to-many | Product ↔ Category | Explicit `ProductCategory` join entity with a composite key |

The explicit `ProductCategory` entity is intentional: juniors can see how a relational junction table represents a many-to-many association.

## REST API capabilities

- CRUD-style operations for products, categories, and customers
- Nested customer-address and customer-order resources
- Product search, price filtering, category filtering, activation filtering, sorting, and pagination
- Category assignment replacement for products
- Inventory adjustments using `PATCH`
- Order creation with stock validation and server-calculated totals
- Order workflow transitions: `Pending → Paid → Processing → Shipped → Delivered`
- Cancellation with inventory restoration
- Standard validation responses from `[ApiController]`
- RFC-style `ProblemDetails` responses with a trace ID
- Health endpoint at `/health`
- Interactive Swagger UI at `/swagger`

## Prerequisites

Verify the .NET 10 SDK:

```bash
dotnet --version
```

The output should begin with `10.`.

For Azure deployment, also install Azure CLI and authenticate:

```bash
az login
az account show --output table
```

## Run locally

```bash
dotnet restore
dotnet build
dotnet run --launch-profile http
```

Open:

- Swagger: `http://localhost:5080/swagger`
- Health: `http://localhost:5080/health`
- Root metadata: `http://localhost:5080/`

For a structured class, use `TRAINING-LAB.md`. You can also open `ECommerceTrainingApi.http` in Visual Studio, Visual Studio Code with REST Client support, or JetBrains Rider.

## Useful training calls

List products with filtering and sorting:

```bash
curl "http://localhost:5080/api/v1/products?search=desk&sort=price-desc&page=1&pageSize=10"
```

Create a product assigned to two categories:

```bash
curl -X POST "http://localhost:5080/api/v1/products" \
  -H "Content-Type: application/json" \
  -d '{
    "sku": "TRV-BAG-001",
    "name": "Compact Travel Backpack",
    "description": "Carry-on friendly backpack",
    "price": 74.99,
    "stockQuantity": 15,
    "isActive": true,
    "categoryIds": [2, 3]
  }'
```

Create an order:

```bash
curl -X POST "http://localhost:5080/api/v1/orders" \
  -H "Content-Type: application/json" \
  -d '{
    "customerId": 2,
    "items": [
      { "productId": 2, "quantity": 1 },
      { "productId": 4, "quantity": 2 }
    ]
  }'
```

## Deploy to Azure App Service

The default script uses the App Service Free `F1` tier. Some subscriptions or regions may not have available F1 quota; set `SKU=B1` only when a paid Basic plan is acceptable.

From the project directory:

```bash
chmod +x scripts/*.sh

APP_NAME="your-globally-unique-app-name" \
RESOURCE_GROUP="rg-ecommerce-training-dev" \
LOCATION="eastus" \
SKU="F1" \
bash scripts/deploy-azure.sh
```

The script runs a Release build and uses `az webapp up` to create or update:

1. A resource group
2. A Linux App Service plan
3. An Azure Web App
4. A ZIP deployment of the compiled .NET application

After deployment:

```text
https://<app-name>.azurewebsites.net/swagger
https://<app-name>.azurewebsites.net/health
```

Stream Azure logs:

```bash
az webapp log tail \
  --resource-group rg-ecommerce-training-dev \
  --name <app-name>
```

## Clean up Azure resources

```bash
RESOURCE_GROUP="rg-ecommerce-training-dev" bash scripts/cleanup-azure.sh
```

Type `DELETE` when prompted. Deleting the resource group prevents accidental ongoing charges if you changed the plan from F1 to a paid tier.

## Recommended junior training sequence

1. Run the API and inspect Swagger.
2. Locate entities, DTOs, controllers, services, and the DbContext.
3. Trace `GET /api/v1/products` from controller to service to EF Core.
4. Inspect the one-to-many relationships in `AppDbContext`.
5. Inspect the `ProductCategory` composite key and many-to-many mapping.
6. Create a customer, add an address, and create an order.
7. Try an invalid order-state transition and examine the `409 ProblemDetails` response.
8. Reduce product stock below zero and examine the business-rule response.
9. Restart the application and observe the seed data being recreated.
10. Deploy to App Service, call the API, view logs, and delete the resource group.

## Production evolution path

When the class is ready to introduce durable relational persistence:

1. Replace `Microsoft.EntityFrameworkCore.InMemory` with the SQL Server, PostgreSQL, or SQLite provider.
2. Move the database configuration to an App Service setting or Key Vault reference.
3. Add EF Core migrations.
4. Add authentication and authorization using Microsoft Entra ID or another OIDC provider.
5. Restrict Swagger in non-development environments.
6. Add automated tests in a separate test project only after the single-module training requirement is relaxed.
7. Add Application Insights, rate limiting, API version governance, and CI/CD.
