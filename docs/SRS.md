# Software Requirements Specification (SRS)

## 1. Introduction

**Purpose:** Define the requirements of the Super Shop Management System.
**Scope:** A web application for a retail shop. It handles users, roles, permissions and navigation, and will handle products, inventory, sales and reports.
**Users:** Admin, Manager, Cashier, Staff, Customer.

## 2. Functional requirements

| ID    | Requirement                                                                                                            | Status  |
| ----- | ---------------------------------------------------------------------------------------------------------------------- | ------- |
| FR-01 | The system shall require login before any page (except login and register) can be opened, including by typing the URL. | Done    |
| FR-02 | The system shall store passwords as hashes.                                                                            | Done    |
| FR-03 | The system shall offer "Remember me" on login and register.                                                            | Done    |
| FR-04 | A visitor shall be able to register; registration shall always create a Customer.                                      | Done    |
| FR-05 | Access shall be controlled by role and by permission, both stored in the database.                                     | Done    |
| FR-06 | An Admin shall create, edit and deactivate users and assign roles.                                                     | Done    |
| FR-07 | User lists shall use server-side pagination, search and role filter.                                                   | Done    |
| FR-08 | An Admin shall create roles and choose their permissions.                                                              | Done    |
| FR-09 | The sidebar menu shall be stored in the database and managed from a screen.                                            | Done    |
| FR-10 | The system shall manage categories and products.                                                                       | Done    |
| FR-11 | The system shall record purchases and update stock.                                                                    | Planned |
| FR-12 | The system shall record sales, produce invoices and reduce stock.                                                      | Planned |
| FR-13 | The system shall show sales, profit and low-stock reports.                                                             | Planned |

## 3. Non-functional requirements

| ID     | Requirement                                                                     |
| ------ | ------------------------------------------------------------------------------- |
| NFR-01 | Security: hashed passwords, anti-forgery tokens, server-side permission checks. |
| NFR-02 | Performance: lists load only one page of rows from the database.                |
| NFR-03 | Usability: responsive layout that works on desktop and mobile.                  |
| NFR-04 | Maintainability: roles, permissions and menu are data, not code.                |
| NFR-05 | Configuration: secrets are kept outside source control.                         |

## 4. Constraints

ASP.NET Core MVC, EF Core and PostgreSQL; developed with Visual Studio.

## 5. Test cases

| ID    | Test                               | Expected result                         | Result |
| ----- | ---------------------------------- | --------------------------------------- | ------ |
| TC-01 | Open the home URL while logged out | Redirect to Sign in                     | Pass   |
| TC-02 | Open /Admin while logged out       | Redirect to Sign in                     | Pass   |
| TC-03 | Login with a wrong password        | "Invalid username or password"          | Pass   |
| TC-04 | Login as admin                     | Dashboard, Admin Panel visible          | Pass   |
| TC-05 | Cashier opens /Admin               | Access Denied                           | Pass   |
| TC-06 | Register a new user                | Signed in as Customer                   | Pass   |
| TC-07 | Register with an existing username | "Username already taken"                | Pass   |
| TC-08 | Users list with 29 users           | 10 per page, 3 pages                    | Pass   |
| TC-09 | Manager opens Users                | View only, no Add/Edit buttons          | Pass   |
| TC-10 | Admin edits own role               | Rejected with a message                 | Pass   |
| TC-11 | Create a role and set permissions  | Users with that role see matching links | Pass   |
| TC-12 | Add a menu item                    | Appears in the sidebar                  | Pass   |
| TC-13 | Hide the Menu Manager link         | Rejected with a message                 | Pass   |
| TC-14 | Products list with 24 items        | 10 per page, 3 pages                    | Pass   |
| TC-15 | Duplicate barcode on a new product | Rejected with a message                 | Pass   |
