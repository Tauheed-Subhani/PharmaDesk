# PharmaDesk

A pharmacy ordering web app (university semester project), built with ASP.NET Core MVC.

Guests browse medicines with prices and pictures. A customer logs in to order. If an order
contains a medicine that needs a prescription, the customer attaches one and a pharmacist
checks it. Pharmacy staff send the order out and mark it delivered. Payment is cash on
delivery. Delivery itself is done by the pharmacy and is not part of the app.

## What each role can do

| Role | Can do |
|---|---|
| Guest | Browse and search the catalog (it updates live), fill a cart |
| Customer | Check out, keep an address book, follow their own orders, get notifications |
| Pharmacist | Approve a prescription order, or reject it with a reason |
| Pharmacy staff | Send approved orders out (stock is taken out here), then mark them delivered |
| Admin | Manage medicines and pictures; create pharmacist and staff accounts; change a user's role, set a new password or remove an account; watch orders, decisions and logins. Cannot change an order or override the pharmacist |

## Run it

You need Visual Studio 2022 (or the .NET 9 SDK) and SQL Server LocalDB (it comes with Visual Studio).

1. Open `PharmaDesk.sln` and press F5, or run `dotnet run`.
2. On the first start the app creates the database, the roles, the demo accounts, 19 medicines (each
   with a demo picture) and 8 demo orders (one or more in every status). Nothing else to set up.

### Test accounts

| Role | Email | Password |
|---|---|---|
| Admin | admin@pharmadesk.com | Admin@123 |
| Pharmacist | pharmacist@pharmadesk.com | Pharma@123 |
| Pharmacy staff | staff@pharmadesk.com | Staff@123 |
| Customer | ali@pharmadesk.com, sara@pharmadesk.com, zara@pharmadesk.com | Customer@123 |

These passwords only work on your own computer. The live site takes its passwords from its settings,
see [docs/DEPLOY.md](docs/DEPLOY.md) (how to put the app online with Azure).

### Start again from zero

Drop the database and run the app. It builds everything again, demo data included.

```
dotnet ef database drop --force
```

(or drop `aspnet-PharmaDesk-...` in SQL Server Management Studio, connected to `(localdb)\MSSQLLocalDB`)

## Unit tests

`PharmaDesk.Tests` holds the unit tests (xUnit). They check the order status rules, the cart, the
prescription rule, the stock rule and the price format. In Visual Studio: Test -> Run All Tests.
Or run `dotnet test`.

They use a pretend database in memory, so they never touch the real one.

## No email

The app sends no emails, so there is no mail server to set up. Every order change shows up as an
in-app notification, and a rejected order shows the pharmacist's reason on the customer's order page.

Forgot password shows the admin's email address. The user writes to the admin, the admin sets a new
password on Admin -> Users -> Manage and gives it to the user outside the app.

## Good to know

- The live updates (notification bell, live queues, live catalog) and the icons and fonts come from
  the internet (CDN). Without internet the pages still work, only without the live updates.
- Prescriptions are private files in `App_Data/prescriptions` (not in Git). Medicine pictures that
  the admin uploads go to `wwwroot/images/medicines` (not in Git). The demo pictures are in
  `wwwroot/images/demo`.
- `/StyleGuide` shows every UI component. It only exists while developing.
- "`SQL Server process failed to start`" when starting: open Task Manager, end any leftover
  `sqlservr.exe`, and start the app again.

## How it is built

```
Controller (thin) -> Service (business rules) -> Repository -> EF Core -> SQL Server
```

`Controllers/`, `Services/`, `Repositories/`, `Models/`, `ViewModels/`, `Data/`, `Hubs/`,
`Views/Shared/Components/`. Interfaces and dependency injection everywhere, a generic
`IRepository<T>`, View Components (cart, categories, notification bell), jQuery AJAX, and
SignalR for the live messages. All order status changes go through one method in
`OrderService`, which enforces the allowed steps and uses a concurrency token.

The full project rules are in `CLAUDE.md`. The sprint plan and the test list for each sprint are
in `docs/SPRINTS.md`. The data model is drawn in `docs/er-diagram.drawio`.
