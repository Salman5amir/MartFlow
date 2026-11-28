# Super Shop Management System

A web-based shop management system built for a Software Engineering course project.
It manages staff, roles, permissions and the navigation menu, and is being extended
with products, inventory, sales (POS) and reports.

## Tech stack

| Layer         | Technology                                        |
| ------------- | ------------------------------------------------- |
| Web framework | ASP.NET Core MVC (.NET 10)                        |
| Data access   | Entity Framework Core 10 (Code First, migrations) |
| Database      | PostgreSQL 18                                     |
| UI            | Razor views, Bootstrap 5, Bootstrap Icons         |
| Tools         | Visual Studio, pgAdmin 4, Git, GitHub             |

## Features completed

- Login with hashed passwords, "Remember me", and public registration (always creates a Customer)
- Authentication and authorization: no page opens by URL without login
- Role-based and permission-based access control, stored in the database
- Dynamic sidebar menu stored in the database (add, edit, hide and delete links from a screen)
- Users module: server-side pagination, search, role filter, create, edit, activate/deactivate
- Roles and Permissions module: create roles and tick permissions with checkboxes
- Menu Manager module
- Input validation, anti-forgery tokens, self-lockout protection
- Products and Categories modules with search, low-stock filter and server-side pagination
- POS counter with barcode input, safe stock deduction, printable invoices, orders grid with cancel and stock restore

## Roadmap

- [x] Authentication and authorization
- [x] Users, Roles and Permissions, Menu Manager
- [x] Products and Categories
- [ ] Inventory and Purchases
- [x] Sales (POS) and invoices
- [ ] Reports and dashboard
- [ ] Logging, unit tests, audit log

## How to run

### Requirements

- Visual Studio with the ASP.NET and web development workload
- .NET 10 SDK
- PostgreSQL 18 and pgAdmin 4

### Steps

1. Clone the repository and open `SuperShopManagement.sln` in Visual Studio.
2. In pgAdmin, create an empty database named `SuperShopDB`.
3. Right-click the project in Solution Explorer and choose **Manage User Secrets**. Paste this and use your own password:
   ```json
   {
     "ConnectionStrings": {
       "DefaultConnection": "Host=localhost;Port=5432;Database=SuperShopDB;Username=postgres;Password=YOUR_PASSWORD"
     }
   }
   ```
4. Press **F5**. On startup the app applies the migrations and seeds the starter data.

### Demo accounts (development only)

| Username | Password    | Role    |
| -------- | ----------- | ------- |
| admin    | Admin@123   | Admin   |
| manager  | Manager@123 | Manager |
| cashier  | Cashier@123 | Cashier |

Change these before any real use.

## Project structure

```
Controllers/     Web request handling (Account, Users, Roles, Menu, Admin, Home)
Models/          Entities and view models
Data/            AppDbContext and DbSeeder
Security/        HasPermission attribute
ViewComponents/  Sidebar menu
Views/           Razor pages
Migrations/      EF Core database migrations
docs/            Diagrams, requirements and test cases
```

## Documentation

See [docs/DIAGRAMS.md](docs/DIAGRAMS.md) and [docs/SRS.md](docs/SRS.md).

## Security notes

- Passwords are hashed with ASP.NET Core `PasswordHasher`; plain passwords are never stored.
- The database password is kept in User Secrets, not in source control.
- Permission checks run on the server for every protected action.
- Public registration can only create the Customer role.

## Author

Salman Samir, Software Engineering course project
