# MartFlow

A web-based shop management system built for a Software Engineering course project.
It manages staff, roles, permissions, products, stock purchases, point-of-sale sales, an online
storefront with delivery tracking, and reports. It includes a Gemini-powered shop assistant.

## Tech stack

| Layer         | Technology                                        |
| ------------- | ------------------------------------------------- |
| Web framework | ASP.NET Core MVC (.NET 10)                        |
| Data access   | Entity Framework Core 10 (Code First, migrations) |
| Database      | PostgreSQL 18                                     |
| UI            | Razor views, Bootstrap 5, Bootstrap Icons         |
| Data grid     | Tabulator 6 (remote pagination and sorting)       |
| Exports       | ClosedXML (Excel), QuestPDF (PDF)                 |
| Charts        | Chart.js                                          |
| Maps          | Leaflet with OpenStreetMap tiles                  |
| AI            | Google Gemini API (called from the server)        |
| Tools         | Visual Studio, pgAdmin 4, Git, GitHub             |

## Features completed

**Security**

- Login with hashed passwords, "Remember me", and public registration (always creates a Customer)
- No page opens by URL without login
- Role-based and permission-based access control, stored in the database and checked on the server
- Anti-forgery tokens, input validation, self-lockout protection
- Account lockout after 5 failed logins (15 minutes); users can change their own password

**Administration**

- Users: create, edit, activate/deactivate, assign roles
- Roles and Permissions: create roles and tick permissions with checkboxes
- Menu Manager: add, edit, hide and delete sidebar links from a screen
- Company settings: name, address, phone, email and logo, shown in the interface and on invoices

**Shop**

- Products and Categories with images, barcodes, reorder level and low-stock filter
- POS counter with barcode input, discount, payment methods and change calculation
- Safe stock deduction inside a database transaction (overselling is impossible)
- Printable invoices; old invoices keep the price and name at the time of sale
- Orders list with cancel, which restores the stock; cashiers see only their own orders
- Suppliers and purchases: receive stock, update cost price, printable goods-received note
- Online storefront: public product browsing, cart, cash-on-delivery checkout, customer order history, staff order processing
- Reports: sales by day/week/month, profit, stock valuation, rule-based restock suggestions

**Delivery**

- Staff pack a confirmed online order, assign a rider and place a delivery pin on a map
- Rider screen: start a delivery and mark it delivered (the order then becomes Completed and paid)
- Company deliveries list with search, filters, Excel and PDF export
- Customers follow their order in five steps and see the delivery pin

**Chatbot**

- Shop assistant on the storefront answers questions about products, prices, stock and the signed-in customer's own orders
- The API key stays on the server; only product data and the customer's own order summary are sent

**Data tables (every table)**

- Tabulator grid
- Server-side pagination, sorting, search and filters
- Excel and PDF export of **all** rows matching the current filters

## Delivery

Online orders are delivered in four stages:

1. Staff **Confirm** the order (Orders screen).
2. Staff click **Pack**, choose a rider and click the map to place the delivery pin. Status: **Packed**.
3. The rider opens **My Deliveries** and presses **Start delivery**. Status: **Out for delivery**.
4. The rider presses **Delivered**. The order becomes **Completed** and the cash is recorded as collected.

- Maps: Leaflet with OpenStreetMap tiles. There is no live GPS; the pin is the delivery address.
- Roles and permissions: `Rider` role; `Delivery.View`, `Delivery.Manage`, `Delivery.Rider`.

## Roadmap

- [x] Authentication and authorization
- [x] Users, Roles and Permissions, Menu Manager, Company settings
- [x] Products and Categories, product images
- [x] Sales (POS) and invoices
- [x] Grid standard: pagination, Tabulator, Excel and PDF
- [x] Inventory and Purchases (add stock)
- [x] Online storefront and customer orders
- [x] Delivery, map and tracking
- [x] AI chatbot (Gemini)
- [x] Reports
- [ ] Logging, unit tests, audit log

## How to run

### Requirements

- Visual Studio with the ASP.NET and web development workload
- .NET 10 SDK
- PostgreSQL 18 and pgAdmin 4
- An internet connection (Tabulator, icons, fonts and map tiles load from a CDN)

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
4. Press **F5**. On startup the app applies the migrations and seeds the starter data
   (company, roles, permissions, menu, 5 categories, 24 sample products and the demo accounts).

**Chatbot (optional):** get a free key at aistudio.google.com/apikey and add `"Gemini": { "ApiKey": "YOUR_KEY", "Model": "gemini-3.5-flash-lite" }` to the same User Secrets file. Without it, the chat button says the assistant is not set up.

Uploaded images (product photos and the company logo) are stored in `wwwroot/uploads/`,
which is not in the repository. Products show a placeholder icon until photos are uploaded.

### Demo accounts (development only)

| Username | Password    | Role    |
| -------- | ----------- | ------- |
| admin    | Admin@123   | Admin   |
| manager  | Manager@123 | Manager |
| cashier  | Cashier@123 | Cashier |
| rider    | Rider@123   | Rider   |

Change these before any real use.

## Project structure

```
Controllers/     Account, Home, Admin, Users, Roles, Menu, Company,
                 Products, Categories, Pos, Orders, Suppliers, Purchases,
                 Shop, Reports, Deliveries, Rider, Chat
Models/          Entities and view models
Data/            AppDbContext and DbSeeder
Helpers/         ExportHelper (Excel/PDF), ImageHelper, CompanyInfoService, GeminiService
Security/        HasPermission attribute
ViewComponents/  Sidebar menu
Views/           Razor pages
wwwroot/js/      grid.js (shared Tabulator setup), shop.js (storefront cart), chat.js (chat window)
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
- The server calculates all prices and totals from the database; the browser cannot change a price.
- Image uploads are checked by extension, size and file content, and stored under random names.
- Sort columns are whitelisted, and grid output is HTML-escaped.
- The Gemini key is used only on the server. The chat sends product data and the signed-in customer's own order summary, never phone numbers, addresses or cost prices.
- Delivery actions are checked on the server: a rider can change only their own deliveries, in the allowed order, and never on a cancelled order.

## Author

Salman Samir, Software Engineering course project
