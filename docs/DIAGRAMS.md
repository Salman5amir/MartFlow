# Diagrams

## 1. Entity Relationship Diagram

```mermaid
erDiagram
    COMPANY ||--o{ USER : employs
    USER_ROLE ||--o{ USER : "is assigned to"
    USER_ROLE ||--o{ ROLE_PERMISSION : has
    PERMISSION ||--o{ ROLE_PERMISSION : "is granted by"

    COMPANY {
        int Id PK
        string Name
        string Address
        string Phone
        string Email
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
```

`MENU_ITEM.PermissionCode` refers to `PERMISSION.Code` by value (not a foreign key), so a menu link can be shown only to roles holding that permission.

## 2. Use Case Diagram

```mermaid
flowchart LR
    Guest([Guest])
    Customer([Customer])
    Cashier([Cashier])
    Manager([Manager])
    Admin([Admin])

    subgraph System[Super Shop Management System]
        UC1(Register account)
        UC2(Login / Logout)
        UC3(View dashboard)
        UC4(View users)
        UC5(Create / edit / deactivate users)
        UC6(View roles)
        UC7(Create roles and set permissions)
        UC8(Manage sidebar menu)
        UC9(Open admin panel)
    end

    Guest --> UC1
    Guest --> UC2
    Customer --> UC2
    Customer --> UC3
    Cashier --> UC2
    Cashier --> UC3
    Manager --> UC2
    Manager --> UC3
    Manager --> UC4
    Manager --> UC6
    Admin --> UC2
    Admin --> UC3
    Admin --> UC4
    Admin --> UC5
    Admin --> UC6
    Admin --> UC7
    Admin --> UC8
    Admin --> UC9
```

Permissions are editable from the Roles screen, so this diagram shows the default setup.

## 3. Class Diagram

```mermaid
classDiagram
    class Company {
        +int Id
        +string Name
        +string Address
        +string Phone
        +string Email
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
    class AccountController {
        +Login()
        +Register()
        +Logout()
        +AccessDenied()
    }
    class UsersController {
        +Index()
        +Create()
        +Edit()
        +ToggleActive()
    }
    class RolesController {
        +Index()
        +Create()
        +Edit()
        +Permissions()
    }
    class MenuController {
        +Index()
        +Create()
        +Edit()
        +Toggle()
        +Delete()
    }
    class AppDbContext

    Company "1" --> "*" User
    UserRole "1" --> "*" User
    UserRole "1" --> "*" RolePermission
    Permission "1" --> "*" RolePermission
    AccountController ..> AppDbContext
    UsersController ..> AppDbContext
    RolesController ..> AppDbContext
    MenuController ..> AppDbContext
    AppDbContext o-- User
    AppDbContext o-- UserRole
    AppDbContext o-- Permission
    AppDbContext o-- MenuItem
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

## 5. Activity Diagram: Request authorization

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