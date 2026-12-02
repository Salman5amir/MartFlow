# Software Requirements Specification (SRS)

## 1. Introduction

**Purpose:** Define the requirements of the Super Shop Management System.
**Scope:** A web application for a retail shop. It handles users, roles, permissions, navigation, products, categories, product images, point-of-sale sales with invoices, and an orders list with exports. It will be extended with purchases, an online storefront, delivery tracking, reports and an AI chatbot.
**Users:** Admin, Manager, Cashier, Staff, Customer.

## 2. Functional requirements

| ID    | Requirement                                                                                                                      | Status  |
| ----- | -------------------------------------------------------------------------------------------------------------------------------- | ------- |
| FR-01 | The system shall require login before any page (except login and register) can be opened, including by typing the URL.           | Done    |
| FR-02 | The system shall store passwords as hashes.                                                                                      | Done    |
| FR-03 | The system shall offer "Remember me" on login and register.                                                                      | Done    |
| FR-04 | A visitor shall be able to register; registration shall always create a Customer.                                                | Done    |
| FR-05 | Access shall be controlled by role and by permission, both stored in the database.                                               | Done    |
| FR-06 | An Admin shall create, edit and deactivate users and assign roles.                                                               | Done    |
| FR-07 | User lists shall use server-side pagination, search and role filter.                                                             | Done    |
| FR-08 | An Admin shall create roles and choose their permissions.                                                                        | Done    |
| FR-09 | The sidebar menu shall be stored in the database and managed from a screen.                                                      | Done    |
| FR-10 | The system shall manage categories and products.                                                                                 | Done    |
| FR-11 | The system shall record purchases and update stock.                                                                              | Done    |
| FR-12 | The system shall record sales, produce invoices and reduce stock.                                                                | Done    |
| FR-13 | The system shall show sales, profit and low-stock reports.                                                                       | Planned |
| FR-14 | Every data table shall use server-side pagination, sorting and search.                                                           | Done    |
| FR-15 | Every data table shall use a Tabulator grid.                                                                                     | Done    |
| FR-16 | Every data table shall export all rows matching the current filters to Excel and PDF.                                            | Done    |
| FR-17 | Products shall have an optional image (JPG, PNG or WEBP, max 2 MB) shown in the product list and on the POS screen.              | Done    |
| FR-18 | The POS screen shall add products by click or barcode entry and calculate totals, discount and change.                           | Done    |
| FR-19 | The server shall calculate all prices and totals from database values, not from browser input.                                   | Done    |
| FR-20 | Cancelling a completed sale shall restore the sold quantities to stock.                                                          | Done    |
| FR-21 | A cashier shall see only their own orders unless granted permission to see all.                                                  | Done    |
| FR-22 | The system shall provide an online storefront for customers.                                                                     | Done    |
| FR-23 | The system shall support delivery assignment and order tracking for both company and customer.                                   | Planned |
| FR-24 | The system shall provide an AI chatbot (Gemini) that answers shop questions.                                                     | Planned |
| FR-25 | The system shall display the company name (MartFlow) in the interface and on invoices.                                           | Done    |
| FR-26 | An Admin shall edit the company name, address, phone, email and logo, and the interface and invoices shall display them.         | Done    |
| FR-27 | The system shall manage suppliers and record goods received, increasing stock and updating the cost price.                       | Done    |
| FR-28 | A visitor shall be able to browse products, search, filter by category and add items to a cart without logging in.               | Done    |
| FR-29 | A logged-in customer shall place a cash-on-delivery order; the server calculates prices, delivery fee and totals.                | Done    |
| FR-30 | A customer shall view and cancel (while pending) only their own orders.                                                          | Done    |
| FR-31 | Staff shall confirm, complete or cancel online orders; cancelling restores stock.                                                | Done    |
| FR-32 | Managers shall view sales reports by day, week and month with profit, product and staff breakdowns, exportable to Excel and PDF. | Done    |
| FR-33 | The system shall report stock value at cost and at selling price.                                                                | Done    |
| FR-34 | The system shall suggest restock quantities from the last 30 days of sales.                                                      | Done    |

## 3. Non-functional requirements

| ID     | Requirement                                                                                                        |
| ------ | ------------------------------------------------------------------------------------------------------------------ |
| NFR-01 | Security: hashed passwords, anti-forgery tokens, server-side permission checks.                                    |
| NFR-02 | Performance: lists load only one page of rows from the database.                                                   |
| NFR-03 | Usability: responsive layout that works on desktop and mobile.                                                     |
| NFR-04 | Maintainability: roles, permissions and menu are data, not code.                                                   |
| NFR-05 | Configuration: secrets are kept outside source control.                                                            |
| NFR-06 | Data integrity: stock is changed by one atomic database update inside a transaction, so overselling is impossible. |
| NFR-07 | Auditability: invoices store the product name, price and cost at the time of sale, so old invoices never change.   |
| NFR-08 | Upload safety: image uploads are checked by extension, size and file content, and stored under random names.       |
| NFR-09 | Stock increases are applied inside a database transaction together with the purchase record.                       |

## 4. Constraints

ASP.NET Core MVC, EF Core and PostgreSQL; developed with Visual Studio.

## 5. Test cases

| ID    | Test                                                  | Expected result                                           | Result |
| ----- | ----------------------------------------------------- | --------------------------------------------------------- | ------ |
| TC-01 | Open the home URL while logged out                    | Redirect to Sign in                                       | Pass   |
| TC-02 | Open /Admin while logged out                          | Redirect to Sign in                                       | Pass   |
| TC-03 | Login with a wrong password                           | "Invalid username or password"                            | Pass   |
| TC-04 | Login as admin                                        | Dashboard, Admin Panel visible                            | Pass   |
| TC-05 | Cashier opens /Admin                                  | Access Denied                                             | Pass   |
| TC-06 | Register a new user                                   | Signed in as Customer                                     | Pass   |
| TC-07 | Register with an existing username                    | "Username already taken"                                  | Pass   |
| TC-08 | Users list with 29 users                              | 10 per page, 3 pages                                      | Pass   |
| TC-09 | Manager opens Users                                   | View only, no Add/Edit buttons                            | Pass   |
| TC-10 | Admin edits own role                                  | Rejected with a message                                   | Pass   |
| TC-11 | Create a role and set permissions                     | Users with that role see matching links                   | Pass   |
| TC-12 | Add a menu item                                       | Appears in the sidebar                                    | Pass   |
| TC-13 | Hide the Menu Manager link                            | Rejected with a message                                   | Pass   |
| TC-14 | Products list with 24 items                           | 10 per page, 3 pages                                      | Pass   |
| TC-15 | Duplicate barcode on a new product                    | Rejected with a message                                   | Pass   |
| TC-16 | Sale with stock too low in a second browser           | Rejected, no order created                                | Pass   |
| TC-17 | Products grid: change page and watch the network tab  | Only the requested page of rows is returned               | Pass   |
| TC-18 | Export Excel with a search filter active              | File contains all matching rows, not one page             | Pass   |
| TC-19 | Export PDF from the Products grid                     | PDF with header, page numbers and all rows                | Pass   |
| TC-20 | Upload a text file renamed to .jpg as a product image | Rejected as not a valid image                             | Pass   |
| TC-21 | Upload an image over 2 MB                             | Rejected                                                  | Pass   |
| TC-22 | Add products to the POS cart by barcode and click     | Items added, totals correct                               | Pass   |
| TC-23 | Complete a cash sale with change                      | Invoice shown, change calculated, stock reduced           | Pass   |
| TC-24 | Cancel a completed sale                               | Status Cancelled, stock restored                          | Pass   |
| TC-25 | Cashier opens another cashier's invoice               | Access Denied                                             | Pass   |
| TC-26 | Deactivate a product, then open POS                   | Product is not listed in POS                              | Pass   |
| TC-27 | Sort the Price column in the Products grid            | Sorted numerically, not alphabetically                    | Pass   |
| TC-28 | Cashier opens /Orders                                 | Sees only their own sales, no Cancel button               | Pass   |
| TC-29 | Change the company name in settings                   | Sidebar, title, login page and invoices show the new name | Pass   |
| TC-30 | Receive 50 units of a product                         | Stock increases by 50 and the cost price updates          | Pass   |
| TC-31 | Two customers order the last unit                     | Second order refused, no order created                    | Pass   |
