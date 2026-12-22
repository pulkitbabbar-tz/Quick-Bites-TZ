# QuickBite API

The backend API for QuickBite, a food-ordering platform:
- **Admins** onboard restaurants.
- **Restaurant managers** run their menus and move orders forward.
- **Customers** sign up, browse, order, track and cancel.

Built with **.NET 10**, **ASP.NET Core controllers**, **EF Core 10** and **PostgreSQL 17**.

---

## Run it from a fresh clone

**Prerequisites**
- [.NET 10 SDK](https://dotnet.microsoft.com/download). `global.json` pins 10.0.x, so a newer default SDK on your machine is fine.
- Docker Desktop (or another Docker engine), running.

```bash
# 1. Start PostgreSQL 17 (data is kept in a named volume between runs)
docker compose up -d --wait

# 2. Run the API (Development: applies migrations and loads sample data on start-up)
dotnet run --project src/QuickBite.Api
```

- Open **http://localhost:5080/scalar** for interactive API docs (the OpenAPI document is at `/openapi/v1.json`).
- Or open **`QuickBite.http`** in VS Code (REST Client extension), Visual Studio or Rider. It exercises every user story, including the failure cases, in order.

Start again with an empty database:

```bash
docker compose down -v && docker compose up -d --wait
```

### Run the tests

```bash
dotnet test
```

| Project | What it covers | Needs Docker? |
|---|---|---|
| `QuickBite.UnitTests` | Business rules in the domain (pricing, delivery fee, status machine, validation) and architecture rules | No |
| `QuickBite.IntegrationTests` | The real API over HTTP against a throwaway PostgreSQL 17 container ([Testcontainers](https://dotnet.testcontainers.org/)): every story, every failure case, concurrency | Yes |

### Sample data

Loaded once into an empty database (Development only).

| Kind | Sample data |
|---|---|
| Restaurants | **1** Spice Route (Bengaluru), **2** Dilli Darbar (Delhi), **3** Coastal Curry House (Mumbai), **4** Midnight Momos (Bengaluru, *closed*) |
| Dishes | 16 across all four categories. #11 Prawn Rava Fry is *unavailable*; 11 are vegetarian. |
| Customers | **1** Asha Verma, **2** Rohan Mehta, **3** Neha Kapoor |
| Orders | 5, covering Placed, Preparing, Delivered and Cancelled |

### Configuration

| Key | Default | Meaning |
|---|---|---|
| `ConnectionStrings:QuickBite` | the docker-compose database (Development) | PostgreSQL connection |
| `DeliveryFee:Fee` | `40` | Delivery fee in INR when the dishes cost less than the threshold |
| `DeliveryFee:FreeDeliveryThreshold` | `500` | From this subtotal upwards, delivery is free |
| `Database:ApplyMigrationsOnStartup` | `true` in Development, `false` otherwise | Apply EF migrations when the app starts |
| `Database:SeedSampleData` | `true` in Development, `false` otherwise | Load the sample data into an empty database |

Any key can be overridden with an environment variable, for example `DeliveryFee__Fee=30`. The delivery fee options are validated at start-up, so the app refuses to start with an invalid value.

---

## API

| Story | Endpoint |
|---|---|
| US-01 Onboard a restaurant | `POST /api/restaurants` |
| US-02 Browse restaurants | `GET /api/restaurants?city=&isOpen=&sortBy=Name\|JoinedAt&sortDirection=Asc\|Desc&page=&pageSize=` |
| US-03 View a restaurant | `GET /api/restaurants/{id}` |
| US-04 Open or close | `PATCH /api/restaurants/{id}/status` `{ "isOpen": true }` |
| US-05 Add a dish | `POST /api/restaurants/{id}/dishes` |
| US-06 Edit a dish | `PUT /api/restaurants/{id}/dishes/{dishId}` |
| US-07 Take a dish off sale | `PATCH /api/restaurants/{id}/dishes/{dishId}/availability` `{ "isAvailable": false }` |
| US-08 Browse a menu | `GET /api/restaurants/{id}/dishes?category=&maxPrice=&availableOnly=&vegetarianOnly=&sortBy=Name\|Price&sortDirection=&page=&pageSize=` |
| US-09 Sign up | `POST /api/customers` |
| US-10 Place an order | `POST /api/orders` |
| US-11 View an order | `GET /api/orders/{id}` |
| US-12 Order history | `GET /api/customers/{id}/orders?status=&page=&pageSize=` |
| US-13 Move an order forward | `PATCH /api/orders/{id}/status` `{ "status": "Preparing" }` |
| US-14 / US-16 Cancel an order | `POST /api/orders/{id}/cancel` `{ "reason": "..." }` |
| US-15 Vegetarian dishes | `isVegetarian` on dish add/edit, `vegetarianOnly=true` on the menu |

Every list returns the same paged shape: `{ items, page, pageSize, totalCount, totalPages }`. Page size is 1–100, default 20.

### Error responses (400 / 404 / 409 / 422)

Every error is an [RFC 9457](https://www.rfc-editor.org/rfc/rfc9457) **ProblemDetails** body (`application/problem+json`) with a `traceId` you can find in the logs.

| Status | When |
|---|---|
| **400** Bad request | The request **on its own** is wrong: missing or malformed fields, values out of range, an unsupported sort field, no dishes or more than 20, a quantity outside 1–10, the same dish twice, a missing or over-long cancellation reason. |
| **404** Not found | The restaurant, customer, dish or order asked for does not exist. |
| **409** Conflict | Duplicate email; a status change that skips a step, goes backwards or starts from a final status; cancelling an order that is no longer Placed; two requests changing the same order at the same moment. |
| **422** Unprocessable | The request is well formed, but **a business rule blocks it once the data is looked up**: the restaurant is closed, or a dish is unavailable or not on this restaurant's menu. The response's `problemDishes` lists every problem dish. |

**The 400 vs 422 convention used throughout:**
- Use **400** when the problem can be seen from the request alone. These cases are rejected by validation before any code runs.
- Use **422** when the request is valid in shape, but the database shows a business rule is blocking it. A dish id that doesn't exist at all is reported with the 422 problem dishes ("not on this restaurant's menu"), because spotting it needs a lookup.

---

## Design

```
src/
  QuickBite.Domain          Business rules. References nothing.
  QuickBite.Application     Use cases (one handler per action), request/response DTOs, interfaces it needs.
  QuickBite.Infrastructure  EF Core + PostgreSQL: mappings, migrations, repositories, read queries, sample data.
  QuickBite.Api             HTTP: controllers, the global exception handler, Program.cs wiring everything together.
tests/
  QuickBite.UnitTests       Domain rules + architecture rules.
  QuickBite.IntegrationTests  Full HTTP tests against real PostgreSQL.
```

Dependencies point inward only: **Api → Infrastructure → Application → Domain**.

**Why split it this way**

- **The rules that matter most are about money and order status.** They live in one place, the `Order` entity, and nothing outside it can change an order:
  - `Order.Place` checks the restaurant is open and every dish is orderable, snapshots dish names and prices, and works out subtotal, delivery fee and total.
  - `Order.MoveTo` and `Order.Cancel` enforce the lifecycle.
  - Entities have private setters, so these methods are the only way in.
  - Because the Domain project has no database or web dependencies, all of this is unit-tested in milliseconds.
- **Use cases are thin.** Each handler loads what the rules need, calls one entity method and saves once. Controllers only bind the request, call a handler and return the status code. Neither contains business rules or try/catch.
- **Reads and writes take different paths.**
  - Writes load entities through repositories so the rules run.
  - Reads (lists and details) are projections straight into response DTOs with `AsNoTracking`, so each screen is a single, lean SQL statement. Order details, including all its lines, are one query (US-11 AC3).
- **The boundaries are enforced, not just agreed.** Architecture tests fail the build if the Domain or Application project ever references EF Core or ASP.NET, or if an entity gets a public setter.

**Key decisions**

| Decision | Reason |
|---|---|
| Order lines copy the dish name and price (snapshot) | An order is a financial record. Later menu edits must not change what a customer was charged. |
| Foreign keys use `DeleteBehavior.Restrict`, and nothing is deleted | Order history is permanent. The database refuses to delete a restaurant, customer or dish that past orders refer to. Dishes are taken off sale instead. |
| `decimal` stored as `numeric(10,2)`, rounding `AwayFromZero` | Exact money in INR to 2 decimal places. Prices with more than 2 decimals are rejected. |
| Delivery fee and threshold come from configuration | US-10 AC8. The domain receives them as a `DeliveryFeePolicy`, so it stays free of configuration code and easy to test. |
| Domain exceptions + one `IExceptionHandler` | Each exception type maps to exactly one status code in one place, so controllers have no try/catch. |
| Email stored lower-case + unique index | "Same email in any case" is one customer. The index also covers two sign-ups at the same instant. |
| PostgreSQL `xmin` row version on orders and restaurants | Optimistic concurrency. If two managers update the same order at once, one gets 409 instead of a silent overwrite. |
| Sort fields are enums | An unknown sort field is a 400 from validation. Nothing user-typed ever reaches SQL as text. |
| `TimeProvider` injected instead of `DateTime.UtcNow` | Time-dependent code can be tested with a fixed clock. |
| `[LoggerMessage]` structured logs | "Order placed", "status changed" and "unexpected error" are logged with named fields (`OrderId`, `Total`, …) and no personal data. |

**Sprint 2 as a live upgrade**

Sprint 2 was built on top of a running Sprint 1 database that already held data. It added two migrations and applied them with `dotnet ef database update`, never recreating anything:
- `AddDishIsVegetarian` adds `IsVegetarian boolean NOT NULL DEFAULT false`, so every existing dish becomes "not vegetarian" (US-15 AC2).
- `AddOrderCancellationDetails` adds the nullable columns `CancellationReason varchar(250)` and `CancelledAt timestamptz`. Orders cancelled before the change stay valid with no reason or time (US-16 AC4). The new "reason is required" rule applies to new cancellations only, enforced by the API and `Order.Cancel`.

**Out of scope** (as the brief says): authentication, payment, delivery tracking, notifications, ratings and any UI. Because there is no login, endpoints take customer and restaurant ids directly. With authentication, these would come from the caller's identity, and ownership checks would be added.
