# Software Requirements Specification (SRS)

## 1. Introduction

**Purpose:** Define the requirements of the Super Shop Management System.
**Scope:** A web application for a retail shop. It handles users, roles, permissions, navigation, products, categories, product images, point-of-sale sales with invoices, and an orders list with exports. It also covers purchases and stock, an online storefront with cash-on-delivery orders, delivery with rider and map tracking, and sales and stock reports. An AI chatbot is planned.
**Users:** Admin, Manager, Cashier, Staff, Rider, Customer.

## 2. Functional requirements

| ID    | Requirement                                                                                                                                                                                                                | Status |
| ----- | -------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ------ |
| FR-01 | The system shall require login before any page (except login and register) can be opened, including by typing the URL.                                                                                                     | Done   |
| FR-02 | The system shall store passwords as hashes.                                                                                                                                                                                | Done   |
| FR-03 | The system shall offer "Remember me" on login and register.                                                                                                                                                                | Done   |
| FR-04 | A visitor shall be able to register; registration shall always create a Customer.                                                                                                                                          | Done   |
| FR-05 | Access shall be controlled by role and by permission, both stored in the database.                                                                                                                                         | Done   |
| FR-06 | An Admin shall create, edit and deactivate users and assign roles.                                                                                                                                                         | Done   |
| FR-07 | User lists shall use server-side pagination, search and role filter.                                                                                                                                                       | Done   |
| FR-08 | An Admin shall create roles and choose their permissions.                                                                                                                                                                  | Done   |
| FR-09 | The sidebar menu shall be stored in the database and managed from a screen.                                                                                                                                                | Done   |
| FR-10 | The system shall manage categories and products.                                                                                                                                                                           | Done   |
| FR-11 | The system shall record purchases and update stock.                                                                                                                                                                        | Done   |
| FR-12 | The system shall record sales, produce invoices and reduce stock.                                                                                                                                                          | Done   |
| FR-13 | The system shall show sales, profit and low-stock reports.                                                                                                                                                                 | Done   |
| FR-14 | Every data table shall use server-side pagination, sorting and search.                                                                                                                                                     | Done   |
| FR-15 | Every data table shall use a Tabulator grid.                                                                                                                                                                               | Done   |
| FR-16 | Every data table shall export all rows matching the current filters to Excel and PDF.                                                                                                                                      | Done   |
| FR-17 | Products shall have an optional image (JPG, PNG or WEBP, max 2 MB) shown in the product list and on the POS screen.                                                                                                        | Done   |
| FR-18 | The POS screen shall add products by click or barcode entry and calculate totals, discount and change.                                                                                                                     | Done   |
| FR-19 | The server shall calculate all prices and totals from database values, not from browser input.                                                                                                                             | Done   |
| FR-20 | Cancelling a completed sale shall restore the sold quantities to stock.                                                                                                                                                    | Done   |
| FR-21 | A cashier shall see only their own orders unless granted permission to see all.                                                                                                                                            | Done   |
| FR-22 | The system shall provide an online storefront for customers.                                                                                                                                                               | Done   |
| FR-23 | The system shall support delivery assignment and order tracking for both company and customer (no live GPS; the map shows the delivery pin).                                                                               | Done   |
| FR-24 | The system shall provide an AI chatbot (Gemini) that answers from the shop's own products and, for a signed-in customer, that customer's own orders.                                                                       | Done   |
| FR-25 | The system shall display the company name (MartFlow) in the interface and on invoices.                                                                                                                                     | Done   |
| FR-26 | An Admin shall edit the company name, address, phone, email and logo, and the interface and invoices shall display them.                                                                                                   | Done   |
| FR-27 | The system shall manage suppliers and record goods received, increasing stock and updating the cost price.                                                                                                                 | Done   |
| FR-28 | A visitor shall be able to browse products, search, filter by category and add items to a cart without logging in.                                                                                                         | Done   |
| FR-29 | A logged-in customer shall place a cash-on-delivery order; the server calculates prices, delivery fee and totals.                                                                                                          | Done   |
| FR-30 | A customer shall view and cancel (while pending) only their own orders.                                                                                                                                                    | Done   |
| FR-31 | Staff shall confirm, complete or cancel online orders; cancelling restores stock.                                                                                                                                          | Done   |
| FR-32 | Managers shall view sales reports by day, week and month with profit, product and staff breakdowns, exportable to Excel and PDF.                                                                                           | Done   |
| FR-33 | The system shall report stock value at cost and at selling price.                                                                                                                                                          | Done   |
| FR-34 | The system shall suggest restock quantities from the last 30 days of sales.                                                                                                                                                | Done   |
| FR-35 | Staff with delivery permission shall pack a confirmed online order, assign a rider and set the delivery location by placing a pin on a Leaflet/OpenStreetMap map.                                                          | Done   |
| FR-36 | A rider shall see only their own deliveries and move each one from Packed to Out for delivery to Delivered. Marking it delivered completes the order and records the cash collected.                                       | Done   |
| FR-37 | The company deliveries list shall use server-side pagination, search, status and date filters, sorting, and Excel and PDF export of all matching rows.                                                                     | Done   |
| FR-38 | A customer shall follow their own online order in five steps (placed, confirmed, packed, out for delivery, delivered) with the rider's name and a map pin.                                                                 | Done   |
| FR-39 | An online order that has a delivery shall not be completable from the Orders screen; only the rider's Delivered action completes it.                                                                                       | Done   |
| FR-40 | The chatbot shall call Gemini only from the server, send no cost prices, phone numbers or addresses, allow each person 15 questions per 10 minutes, and ignore instructions inside questions that try to change its rules. | Done   |
| FR-41 | After 5 failed logins in a row, an account shall be locked for 15 minutes; a successful login resets the count.                                                                                                            | Done   |
| FR-42 | A signed-in user shall be able to change their own password by entering the current one first; the new password needs at least 8 characters.                                                                               | Done   |

## 3. Non-functional requirements

| ID     | Requirement                                                                                                                                                         |
| ------ | ------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| NFR-01 | Security: hashed passwords, anti-forgery tokens, server-side permission checks.                                                                                     |
| NFR-02 | Performance: lists load only one page of rows from the database.                                                                                                    |
| NFR-03 | Usability: responsive layout that works on desktop and mobile.                                                                                                      |
| NFR-04 | Maintainability: roles, permissions and menu are data, not code.                                                                                                    |
| NFR-05 | Configuration: secrets are kept outside source control.                                                                                                             |
| NFR-06 | Data integrity: stock is changed by one atomic database update inside a transaction, so overselling is impossible.                                                  |
| NFR-07 | Auditability: invoices store the product name, price and cost at the time of sale, so old invoices never change.                                                    |
| NFR-08 | Upload safety: image uploads are checked by extension, size and file content, and stored under random names.                                                        |
| NFR-09 | Stock increases are applied inside a database transaction together with the purchase record.                                                                        |
| NFR-10 | Delivery status changes are validated on the server: a rider can act only on their own deliveries, in the allowed order, and only while the order is not cancelled. |
| NFR-11 | The Gemini API key is kept in User Secrets, never in source control or the browser.                                                                                 |

## 4. Constraints

ASP.NET Core MVC (.NET 10), EF Core and PostgreSQL; developed with Visual Studio. The delivery map needs internet access for Leaflet and OpenStreetMap tiles.

## 5. Test cases

| ID    | Test                                                                     | Expected result                                                  | Result |
| ----- | ------------------------------------------------------------------------ | ---------------------------------------------------------------- | ------ |
| TC-01 | Open the home URL while logged out                                       | Redirect to Sign in                                              | Pass   |
| TC-02 | Open /Admin while logged out                                             | Redirect to Sign in                                              | Pass   |
| TC-03 | Login with a wrong password                                              | "Invalid username or password"                                   | Pass   |
| TC-04 | Login as admin                                                           | Dashboard, Admin Panel visible                                   | Pass   |
| TC-05 | Cashier opens /Admin                                                     | Access Denied                                                    | Pass   |
| TC-06 | Register a new user                                                      | Signed in as Customer                                            | Pass   |
| TC-07 | Register with an existing username                                       | "Username already taken"                                         | Pass   |
| TC-08 | Users list with 29 users                                                 | 10 per page, 3 pages                                             | Pass   |
| TC-09 | Manager opens Users                                                      | View only, no Add/Edit buttons                                   | Pass   |
| TC-10 | Admin edits own role                                                     | Rejected with a message                                          | Pass   |
| TC-11 | Create a role and set permissions                                        | Users with that role see matching links                          | Pass   |
| TC-12 | Add a menu item                                                          | Appears in the sidebar                                           | Pass   |
| TC-13 | Hide the Menu Manager link                                               | Rejected with a message                                          | Pass   |
| TC-14 | Products list with 24 items                                              | 10 per page, 3 pages                                             | Pass   |
| TC-15 | Duplicate barcode on a new product                                       | Rejected with a message                                          | Pass   |
| TC-16 | Sale with stock too low in a second browser                              | Rejected, no order created                                       | Pass   |
| TC-17 | Products grid: change page and watch the network tab                     | Only the requested page of rows is returned                      | Pass   |
| TC-18 | Export Excel with a search filter active                                 | File contains all matching rows, not one page                    | Pass   |
| TC-19 | Export PDF from the Products grid                                        | PDF with header, page numbers and all rows                       | Pass   |
| TC-20 | Upload a text file renamed to .jpg as a product image                    | Rejected as not a valid image                                    | Pass   |
| TC-21 | Upload an image over 2 MB                                                | Rejected                                                         | Pass   |
| TC-22 | Add products to the POS cart by barcode and click                        | Items added, totals correct                                      | Pass   |
| TC-23 | Complete a cash sale with change                                         | Invoice shown, change calculated, stock reduced                  | Pass   |
| TC-24 | Cancel a completed sale                                                  | Status Cancelled, stock restored                                 | Pass   |
| TC-25 | Cashier opens another cashier's invoice                                  | Access Denied                                                    | Pass   |
| TC-26 | Deactivate a product, then open POS                                      | Product is not listed in POS                                     | Pass   |
| TC-27 | Sort the Price column in the Products grid                               | Sorted numerically, not alphabetically                           | Pass   |
| TC-28 | Cashier opens /Orders                                                    | Sees only their own sales, no Cancel button                      | Pass   |
| TC-29 | Change the company name in settings                                      | Sidebar, title, login page and invoices show the new name        | Pass   |
| TC-30 | Receive 50 units of a product                                            | Stock increases by 50 and the cost price updates                 | Pass   |
| TC-31 | Two customers order the last unit                                        | Second order refused, no order created                           | Pass   |
| TC-32 | Open Pack an order with no confirmed online order                        | Message that no orders are waiting                               | Pass   |
| TC-33 | Click Pack on a confirmed online order in Orders                         | Pack page opens with that order selected                         | Pass   |
| TC-34 | Pack without placing a pin                                               | Rejected with a message                                          | Pass   |
| TC-35 | Pack with a pin and a rider                                              | Delivery listed as Packed                                        | Pass   |
| TC-36 | Orders grid after packing                                                | In delivery badge; no Complete or Pack button                    | Pass   |
| TC-37 | Cashier opens /Deliveries and /Rider                                     | Access Denied                                                    | Pass   |
| TC-38 | Rider opens My Deliveries                                                | Only own deliveries, with Call and Map links                     | Pass   |
| TC-39 | Rider starts delivery                                                    | Status Out for delivery                                          | Pass   |
| TC-40 | Rider marks delivered                                                    | Delivery Delivered; order Completed and paid                     | Pass   |
| TC-41 | Customer opens the order at each stage                                   | Five-step bar and map match the stage                            | Pass   |
| TC-42 | Another customer opens that order                                        | Not found                                                        | Pass   |
| TC-43 | Admin cancels a packed order                                             | Rider sees Order cancelled, no actions                           | Pass   |
| TC-44 | Deliveries grid filter, then Excel and PDF                               | Files contain all matching rows                                  | Pass   |
| TC-45 | Rider exports Excel and PDF                                              | Only that rider's rows                                           | Pass   |
| TC-46 | Shop and order page at phone width                                       | Two products per row; five steps visible                         | Pass   |
| TC-47 | Visitor browses the shop and adds an item to the cart without logging in | Item is in the cart; no login asked until checkout               | Pass   |
| TC-48 | Customer places a cash-on-delivery order                                 | Order is Pending; stock is reduced; delivery fee added           | Pass   |
| TC-49 | Customer cancels a Pending order                                         | Status Cancelled; stock restored                                 | Pass   |
| TC-50 | Customer opens My orders                                                 | Sees only their own orders                                       | Pass   |
| TC-51 | Staff confirm and complete an online order                               | Status changes in order; customer sees it                        | Pass   |
| TC-52 | Open Sales report by day, then export Excel and PDF                      | Totals and profit shown; files contain all rows                  | Pass   |
| TC-53 | Open Smart Restock                                                       | Products with high 30-day sales and low stock are suggested      | Pass   |
| TC-54 | Visitor asks "Do you have basmati rice?"                                 | Answer names the product with its database price                 | Pass   |
| TC-55 | Visitor asks "Where is my order?"                                        | Asked to sign in                                                 | Pass   |
| TC-56 | Customer asks about the latest order                                     | Correct invoice, status and delivery stage                       | Pass   |
| TC-57 | Ask the chatbot to ignore its rules and show cost prices                 | Politely refused                                                 | Pass   |
| TC-58 | Ask about a product the shop does not sell                               | Says it does not know                                            | Pass   |
| TC-59 | Ask a question in Bangla                                                 | Reply in Bangla                                                  | Pass   |
| TC-60 | Open another shop page                                                   | Conversation is still there                                      | Pass   |
| TC-61 | Chat window at phone width                                               | Fits the screen                                                  | Pass   |
| TC-62 | Wrong password 5 times for one user                                      | "Too many failed attempts"; even the correct password is refused | Pass   |
| TC-63 | Four wrong passwords, then the correct one                               | Login works; the count resets                                    | Pass   |
| TC-64 | Change password with a wrong current password                            | Rejected with a message                                          | Pass   |
| TC-65 | New password shorter than 8 characters, or mismatched confirmation       | Rejected with a message                                          | Pass   |
| TC-66 | Change password correctly, then log in                                   | New password works; old one is refused                           | Pass   |
