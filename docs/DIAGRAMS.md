# Diagrams: MartFlow

## 1. Entity Relationship Diagram

```mermaid
erDiagram
    COMPANY ||--o{ USER : employs
    USER_ROLE ||--o{ USER : "is assigned to"
    USER_ROLE ||--o{ ROLE_PERMISSION : has
    PERMISSION ||--o{ ROLE_PERMISSION : "is granted by"
    CATEGORY ||--o{ PRODUCT : groups
    USER ||--o{ ORDER : "serves as cashier"
    USER ||--o{ ORDER : "places online"
    ORDER ||--o| DELIVERY : "has at most one"
    USER ||--o{ DELIVERY : "delivers as rider"
    ORDER ||--|{ ORDER_ITEM : contains
    PRODUCT ||--o{ ORDER_ITEM : "is sold in"
    SUPPLIER ||--o{ PURCHASE : delivers
    USER ||--o{ PURCHASE : "receives"
    PURCHASE ||--|{ PURCHASE_ITEM : contains
    PRODUCT ||--o{ PURCHASE_ITEM : "is received in"

    COMPANY {
        int Id PK
        string Name
        string Address
        string Phone
        string Email
        string LogoUrl
        bool IsActive
        datetime CreatedAt
    }
    USER_ROLE {
        int Id PK
        string RoleName UK
        string Description
        bool IsActive
    }
    USER {
        int Id PK
        string FullName
        string Username UK
        string PasswordHash
        string Email
        string Phone
        bool IsActive
        datetime CreatedAt
        int CompanyId FK
        int UserRoleId FK
        int FailedLoginCount
        datetime LockoutEnd
    }
    PERMISSION {
        int Id PK
        string Code UK
        string Name
        string GroupName
    }
    ROLE_PERMISSION {
        int RoleId PK
        int PermissionId PK
    }
    MENU_ITEM {
        int Id PK
        string Title
        string Icon
        string Controller
        string Action
        string PermissionCode
        int SortOrder
        bool IsActive
    }
    CATEGORY {
        int Id PK
        string Name UK
        string Description
        bool IsActive
    }
    PRODUCT {
        int Id PK
        string Name
        string Barcode UK
        string Unit
        decimal CostPrice
        decimal SellPrice
        int StockQuantity
        int ReorderLevel
        string ImageUrl
        bool IsActive
        datetime CreatedAt
        int CategoryId FK
    }
    ORDER {
        int Id PK
        string InvoiceNo UK
        datetime OrderDate
        string Channel
        string Status
        string CustomerName
        string CustomerPhone
        decimal SubTotal
        decimal Discount
        decimal Total
        decimal PaidAmount
        string PaymentMethod
        string Notes
        int CashierId FK
        datetime CancelledAt
        string CancelReason
        int CustomerId FK
        string DeliveryAddress
        decimal DeliveryFee
    }
    ORDER_ITEM {
        int Id PK
        int OrderId FK
        int ProductId FK
        string ProductName
        decimal UnitPrice
        decimal UnitCost
        int Quantity
        decimal LineTotal
    }
        DELIVERY {
        int Id PK
        int OrderId FK
        int RiderId FK
        string Status
        double Latitude
        double Longitude
        string Note
        datetime PackedAt
        datetime OutForDeliveryAt
        datetime DeliveredAt
    }
    SUPPLIER {
        int Id PK
        string Name UK
        string ContactPerson
        string Phone
        string Email
        string Address
        bool IsActive
    }
    PURCHASE {
        int Id PK
        string ReferenceNo UK
        datetime PurchaseDate
        string SupplierInvoiceNo
        decimal TotalCost
        string Notes
        int SupplierId FK
        int ReceivedById FK
    }
    PURCHASE_ITEM {
        int Id PK
        int PurchaseId FK
        int ProductId FK
        string ProductName
        int Quantity
        decimal UnitCost
        decimal LineTotal
    }
```

Notes:

- `MENU_ITEM.PermissionCode` refers to `PERMISSION.Code` by value (not a foreign key), so a menu link is shown only to roles holding that permission.
- `ORDER_ITEM` and `PURCHASE_ITEM` copy the product name and prices at the time of the transaction, so old documents never change.
- `ORDER.Channel` is `POS` for counter sales and `Online` for storefront orders. Both use the same table.
- `DELIVERY.OrderId` is unique, so an order has at most one delivery. `RiderId` points to a user with the Rider role.
- Stock (`PRODUCT.StockQuantity`) changes only through sales, cancelled sales and purchases.

## 2. Use Case Diagram

```mermaid
flowchart LR
    Guest([Guest])
    Customer([Customer])
    Cashier([Cashier])
    Manager([Manager])
    Admin([Admin])
    Rider([Rider])

    subgraph System[MartFlow]
        UC1(Register account)
        UC2(Login / Logout)
        UC3(View dashboard)
        UC4(View users)
        UC5(Create / edit / deactivate users)
        UC6(Manage roles and permissions)
        UC7(Manage sidebar menu)
        UC8(Open admin panel)
        UC9(View products and categories)
        UC10(Manage products and categories)
        UC11(Make a sale at the POS counter)
        UC12(View own orders and invoices)
        UC13(View all orders)
        UC14(Cancel a sale)
        UC15(Export tables to Excel / PDF)
        UC16(Edit company settings)
        UC17(View suppliers and purchases)
        UC18(Receive stock from a supplier)
        UC19(Manage suppliers)
        UC20(Browse shop and add to cart)
        UC21(Place a cash-on-delivery order)
        UC22(Track and cancel own online order)
        UC23(Confirm, complete or cancel online orders)
        UC24(Pack an order and assign a rider)
        UC25(View all deliveries)
        UC26(View my deliveries)
        UC27(Start and complete a delivery)
        UC28(View sales reports)
        UC29(Ask the shop assistant)
        UC30(Change own password)
    end

    Guest --> UC1
    Guest --> UC2
    Guest --> UC20
    Customer --> UC20
    Customer --> UC21
    Customer --> UC22
    Guest -->
    Customer --> UC30
    Cashier --> UC30
    Manager --> UC30
    Admin --> UC30
    Rider --> UC30
    Customer --> UC29
    Rider --> UC2
    Rider --> UC3
    Rider --> UC26
    Rider --> UC27
    Manager --> UC23
    Manager --> UC24
    Manager --> UC25
    Manager --> UC28
    Admin --> UC23
    Admin --> UC24
    Admin --> UC25
    Admin --> UC28
    Customer --> UC2
    Customer --> UC3
    Cashier --> UC2
    Cashier --> UC3
    Cashier --> UC9
    Cashier --> UC11
    Cashier --> UC12
    Manager --> UC2
    Manager --> UC3
    Manager --> UC4
    Manager --> UC9
    Manager --> UC10
    Manager --> UC11
    Manager --> UC13
    Manager --> UC14
    Manager --> UC15
    Manager --> UC17
    Manager --> UC18
    Manager --> UC19
    Admin --> UC2
    Admin --> UC3
    Admin --> UC4
    Admin --> UC5
    Admin --> UC6
    Admin --> UC7
    Admin --> UC8
    Admin --> UC9
    Admin --> UC10
    Admin --> UC11
    Admin --> UC13
    Admin --> UC14
    Admin --> UC15
    Admin --> UC16
    Admin --> UC17
    Admin --> UC18
    Admin --> UC19
```

Permissions are editable from the Roles screen, so this diagram shows the default setup. Any role holding the "view" permission of a screen can also export that screen's table.

## 3. Class Diagram

```mermaid
classDiagram
    class Company {
        +int Id
        +string Name
        +string Address
        +string Phone
        +string Email
        +string LogoUrl
        +bool IsActive
    }
    class UserRole {
        +int Id
        +string RoleName
        +string Description
        +bool IsActive
    }
    class User {
        +int Id
        +string FullName
        +string Username
        +string PasswordHash
        +int FailedLoginCount
        +DateTime LockoutEnd
        +string Email
        +string Phone
        +bool IsActive
    }
    class Permission {
        +int Id
        +string Code
        +string Name
        +string GroupName
    }
    class RolePermission {
        +int RoleId
        +int PermissionId
    }
    class MenuItem {
        +int Id
        +string Title
        +string Icon
        +string Controller
        +string Action
        +string PermissionCode
        +int SortOrder
        +bool IsActive
    }
    class Category {
        +int Id
        +string Name
        +string Description
        +bool IsActive
    }
    class Product {
        +int Id
        +string Name
        +string Barcode
        +string Unit
        +decimal CostPrice
        +decimal SellPrice
        +int StockQuantity
        +int ReorderLevel
        +string ImageUrl
        +bool IsActive
    }
    class Order {
        +int Id
        +string InvoiceNo
        +DateTime OrderDate
        +string Channel
        +string Status
        +decimal SubTotal
        +decimal Discount
        +decimal Total
        +decimal PaidAmount
        +string PaymentMethod
        +string DeliveryAddress
        +decimal DeliveryFee
    }
    class OrderItem {
        +int Id
        +string ProductName
        +decimal UnitPrice
        +decimal UnitCost
        +int Quantity
        +decimal LineTotal
    }
    class Supplier {
        +int Id
        +string Name
        +string ContactPerson
        +string Phone
        +string Email
        +bool IsActive
    }
    class Purchase {
        +int Id
        +string ReferenceNo
        +DateTime PurchaseDate
        +string SupplierInvoiceNo
        +decimal TotalCost
    }
    class PurchaseItem {
        +int Id
        +string ProductName
        +int Quantity
        +decimal UnitCost
        +decimal LineTotal
    }
    class Delivery {
        +int Id
        +string Status
        +double Latitude
        +double Longitude
        +string Note
        +DateTime PackedAt
        +DateTime OutForDeliveryAt
        +DateTime DeliveredAt
    }
    class AccountController {
        +Login()
        +Register()
        +Logout()
        +AccessDenied()
        +ChangePassword()
    }
    class UsersController {
        +Index()
        +GetData()
        +Create()
        +Edit()
        +ToggleStatus()
        +ExportExcel()
        +ExportPdf()
    }
    class RolesController {
        +Index()
        +GetData()
        +Create()
        +Edit()
        +Permissions()
    }
    class MenuController {
        +Index()
        +GetData()
        +Create()
        +Edit()
        +Toggle()
        +Delete()
    }
    class CompanyController {
        +Index()
    }
    class ProductsController {
        +Index()
        +GetData()
        +Create()
        +Edit()
        +ToggleStatus()
        +ExportExcel()
        +ExportPdf()
    }
    class CategoriesController {
        +Index()
        +GetData()
        +Create()
        +Edit()
    }
    class PosController {
        +Index()
        +SearchProducts()
        +Checkout()
    }
    class OrdersController {
        +Index()
        +GetData()
        +Invoice()
        +Cancel()
        +ExportExcel()
        +ExportPdf()
    }
    class SuppliersController {
        +Index()
        +GetData()
        +Create()
        +Edit()
        +ExportExcel()
        +ExportPdf()
    }
    class PurchasesController {
        +Index()
        +GetData()
        +Create()
        +SearchProducts()
        +Details()
        +ExportExcel()
        +ExportPdf()
    }
    class DeliveriesController {
        +Index()
        +GetData()
        +Pack()
        +ExportExcel()
        +ExportPdf()
    }
    class RiderController {
        +Index()
        +GetData()
        +Start()
        +Deliver()
        +ExportExcel()
        +ExportPdf()
    }
    class ChatController {
        +Ask()
        +Ping()
    }
    class GeminiService {
        +AskAsync()
    }
    class ExportHelper {
        +ToExcel()
        +ToPdf()
    }
    class ImageHelper {
        +SaveImageAsync()
        +DeleteImage()
    }
    class CompanyInfoService {
        +GetAsync()
        +Clear()
    }
    class AppDbContext

    Company "1" --> "*" User
    UserRole "1" --> "*" User
    UserRole "1" --> "*" RolePermission
    Permission "1" --> "*" RolePermission
    Category "1" --> "*" Product
    User "1" --> "*" Order : cashier
    Order "1" --> "*" OrderItem
    Product "1" --> "*" OrderItem
    Supplier "1" --> "*" Purchase
    User "1" --> "*" Purchase : receives
    Purchase "1" --> "*" PurchaseItem
    Product "1" --> "*" PurchaseItem
    Order "1" --> "0..1" Delivery
    User "1" --> "*" Delivery : rider

    AccountController ..> AppDbContext
    UsersController ..> AppDbContext
    RolesController ..> AppDbContext
    MenuController ..> AppDbContext
    CompanyController ..> AppDbContext
    ProductsController ..> AppDbContext
    CategoriesController ..> AppDbContext
    PosController ..> AppDbContext
    OrdersController ..> AppDbContext
    SuppliersController ..> AppDbContext
    PurchasesController ..> AppDbContext
    UsersController ..> ExportHelper
    ProductsController ..> ExportHelper
    OrdersController ..> ExportHelper
    SuppliersController ..> ExportHelper
    PurchasesController ..> ExportHelper
    ProductsController ..> ImageHelper
    CompanyController ..> ImageHelper
    CompanyController ..> CompanyInfoService
    DeliveriesController ..> AppDbContext
    RiderController ..> AppDbContext
    DeliveriesController ..> ExportHelper
    RiderController ..> ExportHelper
    ChatController ..> AppDbContext
    ChatController ..> GeminiService
```

## 4. Sequence Diagram: Login

```mermaid
sequenceDiagram
    actor U as User
    participant B as Browser
    participant A as AccountController
    participant D as Database

    U->>B: Enter username and password
    B->>A: POST /Account/Login
    A->>D: Find active user and role by username
    D-->>A: User record
    A->>A: Verify password hash
    alt Valid
        A->>D: Load permissions of the role
        D-->>A: Permission codes
        A->>A: Create cookie with role and permission claims
        A-->>B: Redirect to Dashboard
    else Invalid
        A-->>B: Show "Invalid username or password"
    end
```

## 5. Sequence Diagram: POS checkout

```mermaid
sequenceDiagram
    actor C as Cashier
    participant B as Browser (POS screen)
    participant P as PosController
    participant D as Database

    C->>B: Add products, discount, payment
    B->>P: POST /Pos/Checkout (product ids and quantities only)
    P->>D: Load prices of the active products
    P->>P: Calculate subtotal, discount, total (server side)
    alt Invalid cart, discount or payment
        P-->>B: Error message
    else Valid
        P->>D: Begin transaction
        loop Each product
            P->>D: Reduce stock only if stock is enough
            alt Not enough stock
                P->>D: Roll back
                P-->>B: "Not enough stock" message
            end
        end
        P->>D: Save order and order items
        P->>D: Set invoice number INV-000000
        P->>D: Commit
        P-->>B: Order id and change
        B->>B: Open invoice page
    end
```

## 6. Sequence Diagram: Receive stock

```mermaid
sequenceDiagram
    actor M as Manager
    participant B as Browser (Receive stock screen)
    participant P as PurchasesController
    participant D as Database

    M->>B: Choose supplier, add products, quantities and costs
    B->>P: POST /Purchases/Create
    P->>D: Check supplier and products are active
    alt Invalid supplier, product, quantity or cost
        P-->>B: Error message
    else Valid
        P->>D: Begin transaction
        loop Each product
            P->>D: Add quantity to stock and set new cost price
        end
        P->>D: Save purchase and purchase items
        P->>D: Set reference number PUR-000000
        P->>D: Commit
        P-->>B: Purchase id
        B->>B: Open goods-received page
    end
```

## 7. Activity Diagram: Request authorization

```mermaid
flowchart TD
    A([User requests a page]) --> B{Logged in?}
    B -- No --> C[Redirect to Login page]
    B -- Yes --> D{Page needs a permission?}
    D -- No --> G[Show page]
    D -- Yes --> E{Admin or has the permission claim?}
    E -- Yes --> G
    E -- No --> F[Show Access Denied]
```

## 8. Activity Diagram: Server-side grid

```mermaid
flowchart TD
    A([User opens a table page]) --> B[Tabulator requests page 1]
    B --> C[Server applies search, filters and sort]
    C --> D[Server counts matching rows]
    D --> E[Server returns only one page of rows plus the total]
    E --> F[Browser draws the rows and page buttons]
    F --> G{User action}
    G -- Change page or sort --> B
    G -- Search or filter --> B
    G -- Excel or PDF --> H[Server exports ALL matching rows]
    H --> I([File downloads])
```

## 9. Stock flow

```mermaid
flowchart LR
    S[Supplier delivery] -->|Receive stock| P[(Product stock)]
    P -->|POS sale or online order| C[Customer]
    C -.->|Cancelled order| P
```

## 10. State diagrams: order and delivery

```mermaid
stateDiagram-v2
    [*] --> Pending : customer places online order
    Pending --> Confirmed : staff confirms
    Pending --> Cancelled : customer or staff cancels
    Confirmed --> Completed : rider marks delivered
    Confirmed --> Cancelled : staff cancels
    Completed --> [*]
    Cancelled --> [*]
```

```mermaid
stateDiagram-v2
    [*] --> Packed : staff packs, assigns rider, sets pin
    Packed --> OutForDelivery : rider presses Start delivery
    OutForDelivery --> Delivered : rider presses Delivered
    Delivered --> [*]
```

An online order that has a delivery cannot be completed from the Orders screen. Only the rider's **Delivered** action moves it to Completed.

## 11. Sequence Diagram: Pack and deliver an online order

```mermaid
sequenceDiagram
    actor S as Staff
    actor R as Rider
    actor C as Customer
    participant D as DeliveriesController
    participant RC as RiderController
    participant SC as ShopController
    participant DB as Database

    S->>D: POST /Deliveries/Pack (order, rider, map pin)
    D->>DB: Check the order is a Confirmed online order with no delivery
    D->>DB: Check the rider is active and has the Rider role
    alt Invalid
        D-->>S: Error message
    else Valid
        D->>DB: Save delivery as Packed
        D-->>S: Success
    end
    R->>RC: POST /Rider/Start
    RC->>DB: Check the delivery is this rider's and the order is Confirmed
    RC->>DB: Set Out for delivery
    R->>RC: POST /Rider/Deliver
    RC->>DB: Set Delivered, order Completed and paid (one save)
    C->>SC: GET /Shop/OrderDetails
    SC->>DB: Load own order and its delivery
    SC-->>C: Five-step bar and map pin
```

## 12. Sequence Diagram: Shop assistant

```mermaid
sequenceDiagram
    actor U as Visitor or customer
    participant B as Browser (chat window)
    participant C as ChatController
    participant D as Database
    participant G as Gemini API

    U->>B: Type a question
    B->>C: POST /Chat/Ask (question and last turns)
    C->>C: Check length and the 15 per 10 minutes limit
    C->>D: Load active products (no cost price)
    opt Signed-in customer
        C->>D: Load own last 5 orders and delivery status
    end
    C->>G: Rules, shop data and conversation (key stays on the server)
    G-->>C: Answer text
    C-->>B: Reply
    B-->>U: Show the reply
```
