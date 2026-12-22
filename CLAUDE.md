# PharmaDesk - project guide for Claude Code

Read this file at the start of every session. It is the source of truth.
If a request conflicts with it, stop and ask before changing anything.
Sprint tasks and test checklists are in `docs/SPRINTS.md`.

## What this is
A pharmacy ordering web app (university semester project, ASP.NET Core MVC).
Guests browse medicines with prices and images. A customer must log in to order.
If an order contains a prescription-required medicine, a prescription must be attached.
A pharmacist reviews prescription orders. Pharmacy staff process and send out orders.
Delivery itself is done by the pharmacy and is OUT OF SCOPE. Payment is cash on delivery.

The student must be able to explain every line in a viva. Write simple, readable,
beginner-friendly code with short comments. No clever tricks, no extra abstractions.

## Current state
- ALL sprints (0 to 9) are built, tested and committed (ticked in `docs/SPRINTS.md`). The app is feature-complete.
- Changes after Sprint 9: search-first home page (search box, category tiles, medicine grid); development tools, DevController and test email page removed from the admin dashboard; cart and "Add to cart" hidden from Pharmacist, PharmacyStaff and Admin, and `/Cart` blocked for them. Admin user management added (Users -> Manage: change role, set password, remove). ALL email removed (see "No email" below).
- The category tiles with pictures (`CategoryMenu` view component, home page and Medicines page) are the ONLY category filter: no drop-down, no category chips, and no second navbar row (the header is one row: logo, search, account, cart). After "Add to cart" the cart page opens by itself (700 ms, `cart.js`). Every "Continue shopping" / "Browse medicines" link goes to the medicines on the home page (`/#shop`); the Medicines page (`/Catalog`) is only used for the header search results.
- UI refresh decisions: site logo and hero picture come from `Hero/` (copied to `wwwroot/images/site/`); Privacy page renamed "Privacy policy"; only Create account requires a ticked "I agree to the privacy policy" box (not Log in), checked on the server too (no database field is stored); the prescription message lives in the footer; avoid wrapping sections in cards.
- Admin portal look: every admin view sets `ViewData["AdminTab"]`; `_Layout` then shows the admin menu (`_AdminNav`) in the header instead of the search box, a grey page background (`admin-body`) and a short footer. Statuses are plain coloured text there, not pills. White cards (`.admin-card`) are used ONLY in the admin, pharmacist and staff pages, never on customer pages. The dashboard shows real numbers only (newest 8 orders, orders by status, out-of-stock medicines, prescription decisions). Admin orders can be searched by order number or customer name.
- Pharmacist and staff pages use the same look as the admin portal: they set `ViewData["WorkPage"]` to the role name, so `_Layout` adds `admin-body` and the short footer (no menu, each role has one main page).
- Current phase: UI refresh and animations before submission. Do not change features, business rules or the database for UI work. Read `.claude/skills/pharmadesk-ui/SKILL.md` and the animation skills (`animate`, `animation-performance`, `find-animation-opportunities`, `improve-animations`) before UI work.
- `Data/ApplicationUser.cs` is an unused template leftover; `Program.cs` uses the default `IdentityUser`.

## Stack
- C# ASP.NET Core MVC, Razor views, Bootstrap 5, jQuery, AJAX, Bootstrap Icons
- SQL Server (LocalDB in development) with Entity Framework Core migrations
- ASP.NET Core Identity (default IdentityUser, pages in Areas/Identity), 4 roles. Registered with `AddIdentity` (NOT `AddDefaultIdentity`, and no Identity.UI package: those add Microsoft's own account pages). Only these account pages exist: Login, Register, Logout, ForgotPassword, AccessDenied
- SignalR for notifications and live catalog changes
- No email: the app sends no emails at all (MailKit, `IEmailService` and the OTP reset were removed after Sprint 9)
- Session for the cart
- Patterns required by the professor: generic repository `IRepository<T>` / `Repository<T>`, specific repositories, interfaces + dependency injection, View Components, AJAX/jQuery
- NOT used (decided redundant): Dapper, IMemoryCache, IUnitOfWork, custom cookie demos. Azure is an optional last step.

## Roles
| Role | Can do |
|---|---|
| Guest | Browse, search, view details/images, add to cart |
| Customer | Guest + checkout, address book, own order history, notifications |
| Pharmacist | Review prescription orders: approve, or reject with a reason. Nothing else |
| PharmacyStaff | Move Processing orders to On the Way, then Delivered |
| Admin | Add/edit/remove medicines and set images; create Pharmacist and PharmacyStaff accounts; change any non-admin user's role (Customer, Pharmacist, PharmacyStaff); set a new password for any account; remove any non-admin account; monitor orders, pharmacist decisions, login history. CANNOT change order statuses or override the pharmacist |

Role names in code: `Customer`, `Pharmacist`, `PharmacyStaff`, `Admin`.
Only customers can self-register. Internal roles are created by the admin.
- There is exactly ONE admin account (seeded). Nobody can be made Admin, and the admin account's role can never be changed and it can never be removed.
- Removing an account: with no orders or prescription decisions it is really deleted; otherwise its roles are taken away and it is locked for ever (Identity lockout), so its history is kept. No database change.
- A role change, new password or removal signs the user out within a minute (`SecurityStampValidatorOptions.ValidationInterval` = 1 minute in Program.cs).

## Order flow (exact rules)
Statuses (constants in `OrderStatus`, never type the strings elsewhere):
`Pending Review`, `Processing`, `Rejected`, `On the Way`, `Delivered`.

| Situation | Who | Status after |
|---|---|---|
| Order placed, has a prescription medicine | Customer | Pending Review |
| Order placed, no prescription medicine | Customer | Processing |
| Prescription approved | Pharmacist | Processing |
| Prescription rejected (reason required) | Pharmacist | Rejected (final) |
| Staff sends order out (STOCK DEDUCTED HERE) | PharmacyStaff | On the Way |
| Handed over | PharmacyStaff | Delivered |

- One rejected prescription rejects the WHOLE order, including non-prescription items. The customer places a new order.
- ALL status changes go through one method in `OrderService`. It enforces the allowed transitions above, checks the current status first, and uses a concurrency token so two people cannot act on the same order at once. No other code sets `Order.Status`.
- No emails. In-app notifications for every change. A rejected order shows the reason on the customer's order page.

## Stock rule
- Stock is NOT deducted when an order is placed or approved. It is deducted ONLY when staff move the order to On the Way.
- Deduction and status change happen in ONE database transaction. If any item has too little stock: change nothing, keep the order Processing, tell staff which items are short.
- At checkout only check quantity <= current stock. Nothing is reserved. Stock 0 shows "Out of stock" and cannot be added to the cart.
- Rejected orders never had stock deducted, so nothing to restore.

## Medicines, prescription label, images
- Medicine fields: Name, Strength, Category, Price, Stock, RequiresPrescription, ImagePath (nullable), IsActive.
- Only medicines with RequiresPrescription show a red "Prescription required" badge (partial `_PrescriptionBadge`) on cards, details, cart lines, checkout. No badge on others.
- Removing a medicine sets IsActive = false (hidden from the site). Never hard-delete: old orders reference medicines.
- Seeded medicines get a demo picture (real product photos, 1200 x 900 WebP, committed in `wwwroot/images/demo/`), given on startup to a medicine that has no picture yet or still has one of the old demo drawings (.svg). The admin sets or replaces images by editing a medicine, or uploads one when adding a medicine; an uploaded picture is never replaced by a demo one.
- If ImagePath is null/empty, show a grey box with the text "No image available" in the same size as the image (partial `_MedicineImage` - use it everywhere, never write `<img>` for medicines by hand).
- Images: JPG/PNG/WebP, max 2 MB, validated on the SERVER (extension, size, content). Saved as a random GUID file name in `wwwroot/images/medicines/`. Only the relative path is stored in SQL Server (the picture file itself stays on disk). Delete the old file when an image is replaced or a medicine is removed. All access goes through `IFileStorage`.
- Cards use one fixed aspect ratio (4:3, `object-fit: cover`) and `loading="lazy"`.

## Prescriptions
- JPG/PNG/PDF, max 5 MB, random GUID name, stored OUTSIDE wwwroot in `App_Data/prescriptions/`.
- Served only by an action that allows the Pharmacist and the customer who owns the order.
- Required on the SERVER for any order with a prescription medicine (never trust JS alone).

## Data model (EF Core entities)
Users/Roles (Identity), Category, Medicine, Address, Order, OrderItem, PrescriptionReview,
LoginHistory, Notification.
- Order: UserId, Status, PaymentMethod ("Cash on Delivery"), Total, copy of the delivery address (name, phone, lines, city, province, postal code), PrescriptionFile, CreatedAt, concurrency token.
- OrderItem: MedicineId, Quantity, UnitPrice (price at order time).
- PrescriptionReview: OrderId, PharmacistId, Decision (Approved/Rejected), ReasonCategory, ReasonNote, DecidedAt. Turnaround = DecidedAt - Order.CreatedAt.
- LoginHistory: UserId/Email, Time, Success, IpAddress, UserAgent. Written on every login attempt (success AND failure) and on registration.
- Notification: UserId, Message, Link, IsRead, CreatedAt.
- The cart is NOT a table. It lives in Session as a list of {MedicineId, Quantity}.

## Architecture and conventions
```
Controller (thin) -> Service (business rules) -> Repository -> EF Core -> SQL Server
```
Folders: `Controllers/`, `Services/`, `Repositories/` (+ `Repositories/Interfaces/`), `Models/`, `ViewModels/`, `Data/`, `Hubs/`, `Views/Shared/Components/`, `wwwroot/`.
- `IRepository<T>` / `Repository<T>`: GetByIdAsync, GetAllAsync, FindAsync, AddAsync, Update, Remove, SaveAsync. Specific interfaces extend it for real queries (`IMedicineRepository`, `IOrderRepository`).
- Repositories hold queries only, no business rules. Services hold rules. Controllers only call services and return views/JSON.
- Register everything in `Program.cs` with dependency injection. Interfaces: `INotificationService`, `IFileStorage`, `ICartService`, `IOrderService`.
- All data access is async. Use `AsNoTracking()` for read-only lists.
- Reports (review history, login history, dashboard counts) are normal EF Core queries.
- View Components: `CartSummary`, `NotificationBell`, `CategoryMenu`. Use `<vc:...>` in the layout.
- AJAX: use jQuery (`$.get`, `$.post`) returning partial HTML or small JSON. Send the anti-forgery token on every POST.
- SignalR: two hubs. `CatalogHub` (open to guests) and `NotificationHub` (`[Authorize]`, users join a group per role). Push ONLY small messages (ids and changed fields), never whole pages. Controllers/services send through `IHubContext`.
- `INotificationService` saves a Notification row FIRST, then pushes over SignalR (so offline users still see it).

## No email and forgot password
- The app sends NO emails. There is no SMTP server, no `IEmailService` and no MailKit.
- Forgot password shows the admin's email (read from the database: the one user in the Admin role). The user writes to the admin from their own mail app; the admin sets a new password on Admin -> Users -> Manage and gives it to the user outside the app. Resetting a password is outside the app's scope.
- The migration `RemovePasswordResetOtp` dropped the old reset-code table.

## Pharmacist rejection reasons (fixed list + Other)
Prescription unclear or unreadable; Prescription expired; Medicines do not match the prescription; Doctor details or signature missing; Suspected invalid prescription; Other (free text, required). jQuery shows the text box for Other, and the server ALSO requires it.

## UI rules
Goal: a clean, modern, trustworthy healthcare look. Bootstrap is only the base.
```css
:root {
  --brand: #0f766e;  --brand-dark: #0b5a54;  --brand-soft: #e3f1ef;
  --bg: #f7f6f2;     --surface: #ffffff;
  --text: #1c2b2a;   --muted: #61706e;       --border: #e3e6e2;
  --radius: 12px;    --radius-sm: 8px;
}
```
(Full token list, component rules and the "avoid AI-template look" checklist are in `.claude/skills/pharmadesk-ui/SKILL.md`. Read it before ANY UI work.)
- Colours, radius, shadows come from CSS variables in `wwwroot/css/style.css`. No hard-coded colours in views.
- Fonts: IBM Plex Serif (page titles and hero only, weight 600, not italic) and IBM Plex Sans (everything else) from Google Fonts, with fallbacks. Do not use Inter, Roboto, Arial or other common template fonts (Poppins, DM Sans, Manrope, Plus Jakarta Sans, Figtree) as the visible font.
- No template giveaways: no spaced-out capital-letter labels, no "->" arrow icons on buttons or "see more" links (back links keep their arrow), no shine sweeps or floating decorative icons.
- White surfaces on a warm off-white background, one light shadow level, generous spacing. Do not wrap every section in a card (the admin, pharmacist and staff pages are the one exception, see "Admin portal look" above).
- Frosted glass is used in one place only: the navbar. The home hero and the Log in / Create account picture have their words written straight on the picture, with no card.
- Same wording everywhere ("Log in", "Create account", "Add to cart", "Approve", "Reject").
- Every list needs an empty state; slow actions need a loading state; failures need a clear message. Buttons show hover/focus states. Use toasts for feedback.
- Mobile first: no horizontal scrolling at phone width.
- Status badges use `OrderStatus.BadgeClass(...)`. Build the style guide page in Sprint 0 and reuse its components.

## Security rules
- `[Authorize(Roles = "...")]` on every controller/action that is not public. `[ValidateAntiForgeryToken]` on every POST.
- Never trust the client for prices, stock, status, role, or user id. Reload from the database and read the user id from claims.
- A customer may only see their own orders, addresses and notifications.
- Use parameterised EF queries only. No SQL built from strings.
- Prescriptions are private (see above). Never log or expose them.

## Seed data and test accounts (a `DbInitializer` created in Sprint 1 runs on startup)
| Role | Email | Password |
|---|---|---|
| Admin | admin@pharmadesk.com | Admin@123 |
| Pharmacist | pharmacist@pharmadesk.com | Pharma@123 |
| PharmacyStaff | staff@pharmadesk.com | Staff@123 |
| Customer | ali@, sara@, zara@pharmadesk.com | Customer@123 |
The demo customers (and their demo orders) are only created in Development, in a brand new database (no users yet), so removed customers do not come back. Admin, Pharmacist and PharmacyStaff are created whenever they are missing.
Seed medicines (Sprint 2) get the demo pictures (see "Medicines, prescription label, images"). Set `RequireConfirmedAccount = false`.
The passwords above only work in Development. On the live site (Production) they come from the settings `SeedPasswords:Admin`, `:Pharmacist`, `:PharmacyStaff`, and the app refuses to start if one it needs is missing. Never put live passwords in Git. Azure steps: `docs/DEPLOY.md` (App Service on Windows, self-contained .NET 9, Azure SQL).

## Commands
- Build: `dotnet build`    Run: `dotnet run` (or F5 in Visual Studio 2022)
- Unit tests: `dotnet test` (or Test -> Run All Tests in Visual Studio). They are in `PharmaDesk.Tests/` (xUnit, EF Core InMemory database, small hand-written fakes in `TestHelpers.cs`). A changed business rule needs its test changed too.
- Migration: `dotnet ef migrations add <Name>`    Apply: `dotnet ef database update`
  (or Package Manager Console: `Add-Migration <Name>`, `Update-Database`)

## How to work (rules for Claude Code)
1. Work on ONE sprint at a time, the one the student names. Read its section in `docs/SPRINTS.md`.
2. First reply with a short plan: files to create/change and the migration needed. Wait for the student's OK.
3. Build only that sprint's scope. Do not touch unrelated files or refactor working code.
4. Run `dotnet build` and fix errors. Do not say it works until it builds.
5. When finished, list every file created/changed, any migration to run, and the exact steps to test (from `docs/SPRINTS.md`).
6. Do not change the spec in this file without asking. If something is unclear or conflicts, ask.
7. After the student confirms the tests pass, tick the sprint in `docs/SPRINTS.md` and note any decision made.
