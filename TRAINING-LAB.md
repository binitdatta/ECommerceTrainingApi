# Junior Developer Training Lab

## Learning outcome

By the end of this lab, a junior developer should be able to trace an HTTP request through an ASP.NET Core controller, application service, EF Core `DbContext`, and entity model; explain common relational cardinalities; test REST endpoints through Swagger; and deploy a .NET 10 API to Azure App Service.

## Logical architecture

```mermaid
flowchart LR
    Client[Swagger / REST Client / Frontend] --> Controller[API Controllers]
    Controller --> Service[Application Services]
    Service --> DbContext[EF Core AppDbContext]
    DbContext --> Memory[(In-Memory Database)]
    Service --> Problem[ProblemDetails Errors]
```

## Entity relationships

```mermaid
erDiagram
    CUSTOMER ||--o{ ADDRESS : has
    CUSTOMER ||--o{ ORDER : places
    ORDER ||--|{ ORDER_ITEM : contains
    PRODUCT ||--o{ ORDER_ITEM : referenced_by
    PRODUCT ||--o{ PRODUCT_CATEGORY : classified_by
    CATEGORY ||--o{ PRODUCT_CATEGORY : contains
```

## Module 1 — Project anatomy

Open `ECommerceTrainingApi.sln` or `ECommerceTrainingApi.csproj`.

Review these responsibilities:

| Area | Responsibility |
|---|---|
| `Domain/Entities` | Persistent business entities and navigation properties |
| `Contracts` | Public API request and response shapes |
| `Controllers` | HTTP routes, verbs, status codes, and input binding |
| `Services` | Business rules and EF Core queries |
| `Data` | `DbContext`, relationship configuration, and seed data |
| `Mappings` | Converts entities into API response DTOs |
| `Infrastructure` | Consistent exception-to-ProblemDetails handling |
| `Program.cs` | Dependency injection and middleware composition root |

Discussion point: the API does not use a generic repository because EF Core's `DbContext` and `DbSet` already provide repository and unit-of-work behavior. The service layer prevents controllers from containing business logic.

## Module 2 — Run and inspect the API

```bash
dotnet restore
dotnet build
dotnet run --launch-profile http
```

Open `http://localhost:5080/swagger`.

Verify:

1. `GET /health` returns a healthy response.
2. `GET /api/v1/products` returns seeded products.
3. Invalid request bodies produce validation details.
4. Missing entity IDs produce a `404 ProblemDetails` body with a `traceId`.

## Module 3 — One-to-many and many-to-one

Trace the following relationships:

- `Customer.Addresses` is one-to-many.
- `Address.Customer` is the inverse many-to-one navigation.
- `Customer.Orders` is one-to-many.
- `Order.Items` is one-to-many.
- `OrderItem.Product` is many-to-one.

Exercise:

1. Create a customer.
2. Add two addresses.
3. Mark the second address as default.
4. Read the customer and verify that only one address remains default.

## Module 4 — Many-to-many

Inspect `ProductCategory` and its composite key in `AppDbContext`.

Exercise:

1. Create a new category.
2. Create a new product assigned to two categories.
3. Replace its category assignments using `PUT /api/v1/products/{id}/categories`.
4. Retrieve both the product and category to inspect each direction of the relationship.

## Module 5 — REST semantics

Discuss why the API uses:

| Verb | Example | Meaning |
|---|---|---|
| `GET` | `/api/v1/products/1` | Read a resource without changing it |
| `POST` | `/api/v1/orders` | Create a new resource |
| `PUT` | `/api/v1/products/1` | Replace the editable representation |
| `PATCH` | `/api/v1/products/1/stock` | Perform a partial state change |
| `DELETE` | `/api/v1/customers/2` | Remove a resource when business rules permit |

Exercise: call `GET /api/v1/products` with search, category, price, activation, sorting, page, and page-size parameters.

## Module 6 — Business rules

Order creation demonstrates several application rules:

- Customer must exist.
- Product IDs cannot be duplicated within one request.
- Products must exist and be active.
- Requested quantities must be available.
- Unit price is captured by the server.
- Total amount is calculated by the server.
- Inventory is reduced after order creation.
- Cancelling an eligible order restores inventory.

Exercise:

1. Create an order.
2. Move it from `Pending` to `Paid`.
3. Attempt `Paid` directly to `Delivered` and inspect the `409` response.
4. Move it to `Processing` and then cancel it.
5. Verify inventory was restored.

## Module 7 — In-memory persistence limitations

Restart the local API and observe that custom data disappears and seed data returns.

Explain why this design is appropriate only for an inexpensive training lab:

- Process memory is volatile.
- App Service may recycle the process.
- Deployments reset memory.
- Scale-out creates separate datasets per instance.
- The EF Core InMemory provider is not a relational database emulator.

## Module 8 — Azure App Service deployment

```bash
chmod +x scripts/*.sh
APP_NAME="your-globally-unique-app-name" \
RESOURCE_GROUP="rg-ecommerce-training-dev" \
LOCATION="eastus" \
SKU="F1" \
bash scripts/deploy-azure.sh
```

Validate:

```bash
curl "https://<app-name>.azurewebsites.net/health"
curl "https://<app-name>.azurewebsites.net/api/v1/products"
```

View logs:

```bash
az webapp log tail \
  --resource-group rg-ecommerce-training-dev \
  --name <app-name>
```

Restart the web app and demonstrate the data reset:

```bash
az webapp restart \
  --resource-group rg-ecommerce-training-dev \
  --name <app-name>
```

## Module 9 — Suggested assignments

### Beginner

Add `Brand` to products and expose it in create, update, search, and response models.

### Intermediate

Add a `Review` entity where one product has many reviews and one customer can author many reviews. Prevent a customer from reviewing the same product twice.

### Advanced

Replace the in-memory provider with Azure SQL Database, add migrations, and preserve all existing controller contracts.

## Instructor review checklist

- Student can explain why entities are not returned directly from controllers.
- Student can identify where input validation occurs.
- Student can explain one-to-many, many-to-one, and many-to-many cardinalities.
- Student understands why `PUT` and `PATCH` are used differently.
- Student can locate business rules in services.
- Student can interpret `400`, `404`, `409`, and `500` responses.
- Student understands that App Service and database services have separate lifecycle and cost characteristics.
- Student deletes the Azure resource group after the lab.
