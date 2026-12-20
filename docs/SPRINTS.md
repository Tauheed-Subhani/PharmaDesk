# PharmaDesk sprints and how to test each one

Tick `[x]` when every test in a sprint passes. Do not start the next sprint before that.

## How to run a sprint with Claude Code
Paste this, changing the sprint:
> Read CLAUDE.md and docs/SPRINTS.md. We are doing **Sprint 2** only. First give me a short plan (files to create or change, migration needed). Wait for my OK before writing code.

After it builds: run the app, do the **How to test** list yourself, fix failures with Claude, then commit to Git (`Sprint N: short description`).

## Test setup (do once)
- **Accounts:** see CLAUDE.md (admin, pharmacist, staff, ali, sara, zara).
- **Two browsers or one normal and one private window**, so you can be two users at once.
- **Browser DevTools (F12):** Network tab shows AJAX calls; device toolbar tests phone width.
- **Database viewer:** SSMS or Azure Data Studio, connected to `(localdb)\MSSQLLocalDB`. Table names below follow EF defaults. Adjust if yours differ.
- **Mailbox:** not needed any more (the app sends no emails since the change after Sprint 9).
- **Test files:** a small JPG, a small PDF, a JPG larger than 5 MB, and a `.txt` file renamed to `.jpg`.
- **Reset database:** drop the database, run the app, and the seeder recreates everything.

---

## Sprint 0 - Design base  [x]
**Build:** check the fresh template builds and runs. Design tokens in `wwwroot/css/style.css` (replace the template's look, remove the template's default navbar styling and sample pages). Shared `_Layout` with navbar and footer using the tokens, Google Fonts, Bootstrap Icons. A `/StyleGuide` page (development only) showing: buttons, form inputs, a medicine card with an image, a medicine card with "No image available", the Prescription required badge, all 5 status badges, a table, an empty state, a toast. ER diagram of the data model (draw.io) saved in `docs/`.
**Done when:** the style guide looks right and is approved by you. Every later page reuses these components.
**How to test**
1. Run the app. The template's default home and Privacy content is gone or replaced.
2. Open `/StyleGuide`. Every component is visible and uses the brand colours and fonts from the tokens.
3. Both medicine cards are exactly the same size.
4. DevTools device toolbar at 375 px wide: no horizontal scrollbar.
5. The ER diagram contains every table listed in CLAUDE.md.
6. Look at it yourself. If anything looks like a generic template, tell Claude exactly what and have it simplify.

## Sprint 1 - Foundation  [x]
**Build:** in `Program.cs`: `.AddRoles<IdentityRole>()` and `RequireConfirmedAccount = false`. The 4 roles and demo accounts (admin, pharmacist, staff, ali, sara, zara) created by a `DbInitializer` on startup. Restyle the scaffolded Login and Register pages with the design system (and scaffold ForgotPassword, ResetPassword and AccessDenied for later). Register adds the Customer role. Placeholder home page per role (Customer, Pharmacist, PharmacyStaff, Admin) with proper empty states, and a redirect to the right one after login. Access Denied page. `LoginHistory` table, written on every login attempt (success and failure) and on registration. `IEmailService` with SMTP settings in user-secrets and a dev-only test send.
**Done when:** all four roles log in to their own home, and failed and successful logins are recorded.
**How to test**
1. Drop the database and run. Check `SELECT Name FROM AspNetRoles` returns 4 roles.
2. Log in as each of the 4 role accounts. Each lands on its own home page.
3. Logged out, open `/Admin`: you are sent to the login page.
4. Logged in as a customer, open `/Admin` and `/Pharmacist`: you get the Access Denied page (not a 404 or an error).
5. Log in with a wrong password, then the right one. `SELECT * FROM LoginHistories ORDER BY Id DESC` shows one failed and one successful row with IP.
6. Register a new user. In `AspNetUserRoles` they have the Customer role, and a LoginHistory row exists.
7. Trigger the test email. It appears in smtp4dev.
8. Login and Register pages match the style guide and work at 375 px width.

## Sprint 2 - Catalog and images  [x]
**Build:** `IRepository<T>`, `Repository<T>`, `IMedicineRepository`, `IFileStorage` (public images). Medicine gets `ImagePath` (nullable) and `IsActive`. Seed medicines without images. Admin Medicines page: list, add (optional image), edit (set/replace image), remove (hide). Public Catalog page with AJAX search and category filter. Details page. Partials `_PrescriptionBadge` and `_MedicineImage`. `CategoryMenu` view component.
**Done when:** guests browse, the admin manages medicines and images.
**How to test**
1. **Logged out**, open the catalog: all medicines show, each with a "No image available" box. Only prescription medicines have the red badge.
2. Type part of a name in search: the list filters **without a page reload** (Network tab shows an XHR request). Try a category filter, then both together, then a search with no results (empty state appears).
3. Log in as admin, add a medicine with a JPG. It shows in the catalog with its image. The file exists in `wwwroot/images/medicines/` with a random name, and `ImagePath` in `Medicines` is set.
4. Add or edit with a 5 MB JPG, the `.txt` renamed to `.jpg`, and a `.gif`: each is rejected with a message and nothing is saved.
5. Edit a seeded medicine and give it an image: the "No image available" box becomes the picture.
6. Replace that image: the old file is gone from the folder.
7. Remove a medicine: it disappears from the catalog. In SQL the row still exists with `IsActive = 0`. Opening its details URL directly shows not found.
8. Set a medicine's stock to 0: it shows "Out of stock".
9. As a customer or a guest, try the admin add URL: denied or sent to login.

## Sprint 3a - Cart  [x]
**Build:** `ICartService` using Session. AJAX Add to cart. `CartSummary` view component in the navbar. Cart page: change quantity, remove, total. Quantity capped by stock. Prescription badge on cart lines and a notice if any item needs one. Checkout button that sends guests to login and back.
**Done when:** a guest can fill a cart and carry it through login.
**How to test**
1. As a guest, add two medicines. The navbar count updates **without a reload**.
2. Refresh: the count stays. Open a private window: the cart there is empty.
3. Add the same medicine twice: one line, quantity 2.
4. Try a quantity above stock: blocked with a message. A stock-0 medicine has a disabled Add button.
5. In DevTools, resend the add request with a negative quantity and with a non-existent medicine id. The server rejects both.
6. The cart total equals price x quantity for each line (check by hand).
7. A cart with a prescription medicine shows the Prescription required badge and the notice.
8. As a guest, click Checkout, log in: you return to checkout with the cart intact.
9. As admin, remove a medicine that is in someone's cart: the cart marks it unavailable.

## Sprint 3b - Checkout  [x]
**Build:** `Address` entity and address book. Checkout page: choose or add an address (phone required), prescription upload required if any item needs it, Cash on Delivery summary. `OrderService.PlaceOrder`: reload prices and stock from the database, create Order and OrderItems (price snapshot, address copy), status Pending Review if a prescription medicine is present else Processing, save the prescription privately, empty the cart. **No stock deduction.**
**Done when:** both order types can be placed correctly.
**How to test**
1. Cart with only non-prescription items: place order. Status is `Processing`.
2. Cart with a prescription item and **no file**: blocked. Repeat with JavaScript disabled in DevTools: the server still blocks it.
3. Same cart with a valid JPG or PDF: status `Pending Review`. The file is in `App_Data/prescriptions/` with a random name. Typing a URL to it in the browser does not open it.
4. Upload the `.txt`-as-`.jpg` and the 5 MB+ file: both rejected.
5. Mixed cart (prescription and non-prescription) with a prescription: `Pending Review`.
6. Change a price in admin after adding to the cart, then check out: `OrderItems.UnitPrice` holds the current database price and the total is right.
7. Edit your address afterwards: the old order's address copy in SQL is unchanged.
8. Leave the phone empty: validation error.
9. `SELECT Stock FROM Medicines` is the same before and after ordering.
10. The cart is empty after the order. Another customer cannot see this order.

## Sprint 4 - Pharmacist review  [x]
**Build:** Pharmacist queue (Pending Review only), review detail with a prescription viewer (authorised action), Approve and Reject with a reason dropdown plus Other text, `PrescriptionReview` rows, `OrderService` review method with status check and concurrency token, live counters.
**Done when:** approve and reject work and are recorded.
**How to test**
1. As pharmacist, the queue shows only Pending Review orders. A non-prescription order never appears.
2. Open a prescription: the image or PDF displays. Open the same URL logged out or as a different customer: denied. As the owning customer: allowed.
3. Approve an order: it becomes `Processing`. `PrescriptionReviews` has a row with decision, your pharmacist id and `DecidedAt`.
4. Reject with no reason: blocked. Choose Other with an empty box: blocked, also with JavaScript disabled.
5. Reject with a listed reason, then with Other plus text: order is `Rejected`, reason saved. The whole order is rejected, including non-prescription items.
6. `Medicines.Stock` has not changed after a rejection.
7. Open the same order in two browsers. Approve in the first, then try to act in the second: it says the order was already reviewed. Only one review row exists.
8. The pharmacist cannot open `/Admin` or the staff pages. The admin cannot call approve or reject (try the URL).

## Sprint 5 - Staff and order history  [x]
**Build:** Staff queue (Processing). Order detail. `MarkOnTheWay` in `OrderService`: one transaction that checks stock for every item, deducts it, and sets On the Way. `MarkDelivered`. Customer My Orders and Order detail with a status timeline.
**Done when:** the full order lifecycle works and stock moves only at On the Way.
**How to test**
1. As staff, the queue shows Processing orders (approved prescription orders and non-prescription orders).
2. Note the stock of an ordered medicine in SQL. Click On the Way: status changes and stock drops by exactly the quantity.
3. Lower a medicine's stock below an order's quantity and click On the Way: it is blocked, the short items are listed, the status stays Processing, and **no** item's stock changed. Restock as admin and try again: it works.
4. Click Delivered after On the Way: works. Try to jump Processing to Delivered (POST by URL): rejected. Rejected and Delivered orders cannot change.
5. Double-click On the Way quickly: stock is deducted once.
6. As a customer, My Orders shows only your orders with correct statuses. Changing the order id in the URL to another customer's order gives not found or denied.
7. A pharmacist, customer or admin calling the staff actions by URL is denied.

## Sprint 6 - Email and password reset  [x]
> **Replaced after Sprint 9 (decision):** all email was removed. No MailKit, no `IEmailService`, no OTP reset, and the `PasswordResetOtp` table was dropped (migration `RemovePasswordResetOtp`). Forgot password now shows the admin's email; the admin sets a new password on Admin -> Users -> Manage. A rejected order shows its reason on the customer's order page. The tests below no longer apply.

**Build:** MailKit `EmailService`. Rejection email (with the reason) and On the Way email, wrapped in try/catch. Forgot-password flow: request, verify OTP, reset. `PasswordResetOtp` table with the rules in CLAUDE.md.
**Done when:** the right emails go out and the OTP flow is secure.
**How to test**
1. Reject an order: an email with the reason reaches smtp4dev. Mark On the Way: an email arrives. Approve and Delivered: no email.
2. Stop smtp4dev and change a status: the change still succeeds and the error is logged.
3. Forgot password with an unknown email: the same message as for a real one, and no email.
4. Known email: a 6-digit code arrives.
5. Enter a wrong code 5 times: locked. The correct code afterwards is refused.
6. Set the expiry to 1 minute in a dev setting, wait, then use the code: expired.
7. Request a second code: the first one no longer works.
8. Request twice within a minute: the second is refused.
9. Use the correct code and set a new password: you can log in with it and not with the old one. A weak password is refused by the Identity rules.
10. `SELECT * FROM PasswordResetOtps`: it holds a hash, not the 6-digit code.

## Sprint 7 - Admin monitoring  [x]
**Build:** Admin dashboard counts. Orders list (filter by status and date) and a read-only order detail. Review history with decision, reason, pharmacist, `DecidedAt`, turnaround and filters, plus a count per reason. Login history with filters and paging. Users page to create Pharmacist and PharmacyStaff accounts.
**Done when:** the admin can see everything and change nothing about orders.
**How to test**
1. Each dashboard number equals the matching SQL count.
2. Review history lists every decision made so far. Check one turnaround by hand (`DecidedAt` minus order time). The reason counts match SQL.
3. Login history shows the attempts from earlier sprints. Filters work. Create more than a page of rows and check paging.
4. Create a pharmacist: they can log in and land on the pharmacist home. Same for staff. A duplicate email is refused.
5. The admin pages have no approve, reject or status buttons. Posting those actions directly is denied.
6. Customer, pharmacist and staff cannot open any admin page.

## Sprint 8 - SignalR and notifications  [x]
**Build:** `Notification` repository, `INotificationService` (save then push), `NotificationHub` (`[Authorize]`, role groups), `CatalogHub` (public), `NotificationBell` view component (unread count, latest 5, AJAX mark as read), events from CLAUDE.md, live catalog updates last.
**Done when:** live updates arrive without refreshing and offline users still see their notifications.
**How to test (use two browsers)**
1. Customer places a prescription order: the pharmacist's open browser gets a toast and the bell goes up by one **without refreshing**. A `Notifications` row exists for each pharmacist.
2. Pharmacist approves: staff and the customer are notified live.
3. Reject, On the Way and Delivered each notify the customer live.
4. Log the customer out, change a status, log the customer back in: the bell shows the unread notification from the database.
5. Mark as read: the count drops and stays after refresh.
6. A different customer never sees these notifications.
7. As a logged-out guest on the catalog, have the admin add a medicine: the card appears live. Edit the price, set stock to 0, remove it: each updates live. The Network tab shows small WebSocket messages, not page reloads.
8. A logged-out user trying to connect to the notification hub is refused.

## Sprint 9 - Polish and test  [x]
**Build:** UI pass using the style guide, loading, empty and error states, custom error pages, phone layout, demo data (at least 12 medicines, some with images, orders in every status), code cleanup, short README.
**Done when:** the full scenarios below pass on a fresh database.
**How to test**
1. **Fresh start:** drop the database, run. The seeder works and demo data appears.
2. **Happy path:** guest browses, adds a prescription and a non-prescription item, checks out (logs in), places the order. The pharmacist approves. Staff mark On the Way and then Delivered. The customer sees every step and every notification.
3. **Rejection path:** same order, but the pharmacist rejects with Other plus text. Customer gets the email and notification. The customer places a new order.
4. **Forgot password** end to end.
5. **Admin check:** review history, login history, orders list all show the above.
6. **Security spot check:** try every role's URLs while logged in as the wrong role.
7. **Phone width (375 px):** every page, no horizontal scroll, buttons tappable.
8. Run in Chrome and Edge.
