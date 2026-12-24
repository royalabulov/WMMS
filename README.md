# WMMS – Warehouse & Market Management API

[![Tests](https://github.com/royalabulov/WMMS/actions/workflows/tests.yml/badge.svg?branch=main)](https://github.com/royalabulov/WMMS/actions/workflows/tests.yml)

A REST API for running warehouses and the markets they supply: receiving stock, transferring it to a market, selling it, and reporting on sales.

Built with **ASP.NET Core 10**, **EF Core 10**, **SQL Server** and **ASP.NET Core Identity**.

![Swagger UI](docs/swagger.png)

## Features

- **Stock tracking** for each warehouse and market. Quantities can never go below zero.
- **Safe simultaneous requests**: if two requests change the same stock at once, only one succeeds. The other gets `409 Conflict` and can be retried.
- **Transfers** from a warehouse to its market. Changing or deleting a transfer moves the stock back accordingly.
- **Sales** with several products per request. Each sale reduces the market's stock and uses the market's own price, or the catalogue price if the market has not set one. Expired products cannot be sold.
- **Sales report** for a date range, grouped by month, day and product.
- **JWT authentication** with refresh tokens, which are revoked on logout and when the password changes.
- **Login lockout**: five wrong passwords in a row lock the account for 15 minutes. Wrong passwords sent when changing a password count too.
- **Role and ownership checks**: a user needs the right role and can only work with their own warehouse or market. Admins can access everything.

## How it works

```mermaid
flowchart LR
    A[Admin] -->|creates accounts| S[Storekeeper]
    A -->|creates accounts| M[Market manager]
    S -->|adds stock| W[(Warehouse)]
    W -->|transfer| K[(Market)]
    M -->|sells from| K
    K --> R[Sales report]
```

| Role | Can do |
|---|---|
| `Admin` | Manage accounts, roles and products; update or delete any warehouse or market; work with all stock, transfers and sales |
| `WareHouse` (storekeeper) | Manage products, their own warehouse, its stock and its transfers |
| `Manager` (market manager) | Manage their own market, its stock and its sales |

## Architecture

```mermaid
flowchart TD
    API["WarehouseMarketManagementSystem(WMMS)<br/>controllers, authentication, Swagger"] --> BLL["WMMS.BLL<br/>services, DTOs, mapping"]
    API --> DAL["WMMS.DAL<br/>EF Core, repositories, migrations"]
    BLL --> Domain["WMMS.Domain<br/>entities, repository interfaces"]
    DAL --> Domain
```

- The business layer depends on interfaces in `WMMS.Domain`, not on EF Core repositories in `WMMS.DAL`.
- Services save through a **unit of work**, so a transfer and both stock changes are committed together.
- `Inventory` is the shared base class for warehouse and market stock. It is the one place that enforces the non-negative rule.
- Each stock row has a SQL Server `rowversion`, and a unique index allows one row per product in each market and warehouse. The unit of work turns a rejected save into a `409 Conflict`.
- `OwnershipService` decides whether the current user may access a given warehouse or market.

## Getting started

### Requirements

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- SQL Server, Express or LocalDB
- EF Core tools: `dotnet tool install --global dotnet-ef --version 10.0.16`

### 1. Configure

Secrets are kept out of the repository. From the repository root, in PowerShell:

```powershell
$project = "WarehouseMarketManagementSystem(WMMS)"

dotnet user-secrets set "ConnectionStrings:WMMS" "Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=WMMS;Integrated Security=True;TrustServerCertificate=True;" --project $project
dotnet user-secrets set "AppSettings:Secret" "<random text, at least 32 characters>" --project $project
dotnet user-secrets set "AdminUser:Email" "admin@example.com" --project $project
dotnet user-secrets set "AdminUser:Password" "<a strong password>" --project $project
```

The API does not start if `AppSettings:Secret` is missing or too short. The roles and the first admin account are created at startup.

Outside development, use environment variables instead, for example `AppSettings__Secret`.

### 2. Create the database

```powershell
dotnet ef database update --project WMMS.DAL --startup-project $project
```

### 3. Run

```powershell
dotnet run --project $project --launch-profile http
```

Open <http://localhost:5043/swagger>, call `POST /api/Login/Login` with the admin account, then paste the returned token into **Authorize**.

## API overview

Routes follow `/api/{controller}/{action}`. Swagger lists every endpoint with its request body.

| Controller | Purpose | Roles |
|---|---|---|
| `Login` | Log in, refresh a token, log out, change password | Anyone; logout needs a token |
| `Register` | Create storekeepers and managers, assign roles | Admin |
| `Role` | Manage roles | Admin |
| `Product` | Product catalogue | Read: any signed-in user. Write: Admin, WareHouse. Delete: Admin |
| `WareHouse` | Warehouses | Read: any signed-in user. Create: WareHouse. Update: Admin, WareHouse. Delete: Admin |
| `WareHouseInventory` | Warehouse stock | Admin, WareHouse |
| `Market` | Markets | Read: any signed-in user. Create: Manager. Update: Admin, Manager. Delete: Admin |
| `MarketInventory` | Market stock | Admin, Manager |
| `StockTransfer` | Transfers from warehouse to market | Admin, WareHouse. Managers can read their market's transfers |
| `Sale` | Record sales, sales report | Admin, Manager |

Mistakes in a request return a `4xx` status:

- `400`: invalid data, such as a weak password or not enough stock
- `404`: the record does not exist, or there is nothing to list
- `409`: the change conflicts with existing data, such as deleting a product that is still in use

Service responses share one shape:

```json
{
  "data": true,
  "isSuccess": true,
  "errorMessage": null,
  "statusCode": 200,
  "errors": null
}
```

## Tests

```powershell
dotnet test WMMS.Tests
```

The tests start the real API. They cover:

- refresh token handling on logout and password change, and the startup check for the JWT secret (in-memory database)
- locking an account after repeated wrong passwords, also when they are sent at the same time (in-memory and temporary SQL Server database)
- product names: requests need only the product ID, and lists always show the current catalogue name (SQL Server)
- which roles may call each endpoint; adding an endpoint without listing its roles fails a test (in-memory database)
- users reaching only their own warehouse, market, stock, transfers and sales (temporary SQL Server database)
- simultaneous sales, transfers and stock entries (temporary SQL Server database)
- mistakes in a request returning `4xx` instead of `500` (temporary SQL Server database)
- sales using the market's price, and rejecting expired products, short stock and empty sales (temporary SQL Server database)

Temporary databases are deleted afterwards. They use LocalDB by default. To use another server, set `WMMS_TEST_SQL` to its connection string.

GitHub Actions runs all tests on every pull request and on every push to `main`.

## Known limitations

- List endpoints are not paginated.
