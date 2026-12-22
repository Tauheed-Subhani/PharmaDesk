# Putting PharmaDesk online (Azure)

The website runs on **Azure App Service** and the database on **Azure SQL Database**.
Names of buttons in the Azure portal can change a little over time.

Never write a real password in this file, in `appsettings.json` or anywhere else in Git.

## 1. Azure account

1. Open https://azure.microsoft.com/free/students and sign up with your university email.
2. Choose **Azure for Students** (not "Azure for Students Starter": the free database does not work with it).

## 2. Database

1. Azure portal -> search **SQL databases** -> **Create**.
2. If you see **Apply offer** (free database), click it.
3. Resource group: create `pharmadesk`. Database name: `PharmaDesk`.
4. Server: **Create new**. Choose **SQL authentication**, and pick an admin login and a strong password. Keep them safe.
   If a region is refused, try another one, and use the same region for the website.
5. When the free limit is reached: choose **Auto-pause the database until next month** (so it never costs money).
6. Networking: **Public endpoint**, and **Allow Azure services and resources to access this server** = Yes.
7. Create it. Then open the database -> **Connection strings** -> copy the **ADO.NET (SQL authentication)** one
   and put your password in it. Change `Connection Timeout=30` to `Connection Timeout=60` (a sleeping database needs time to wake up).

## 3. Website

1. Azure portal -> **App Services** -> **Create** -> **Web App**.
2. Resource group `pharmadesk`. The name becomes the address, for example `pharmadesk-yourname`.
3. Publish: **Code**. Runtime: any .NET version (the app brings its own). Operating system: **Windows**.
4. Plan: **Free F1**. Create it.

## 4. Settings

Open the web app -> **Settings** -> **Environment variables**.

**App settings** (add these four, with your own strong passwords: at least 6 characters, with a capital letter,
a small letter, a number and a symbol):

| Name | Used for |
|---|---|
| `SeedPasswords:Admin` | admin@pharmadesk.com |
| `SeedPasswords:Pharmacist` | pharmacist@pharmadesk.com |
| `SeedPasswords:PharmacyStaff` | staff@pharmadesk.com |
| `SeedPasswords:Customer` | ali@, sara@ and zara@pharmadesk.com |

**Connection strings** (add one): name `DefaultConnection`, type `SQLAzure`, value = the text from step 2.7.

Add all four BEFORE publishing: the demo customers and demo orders are only created in a completely new database.

Click **Apply**. Then **Configuration** -> **General settings** -> **Web sockets** = On (for the live updates).

The four passwords are only read when an account is created for the first time. Later, change a password in the
website itself: Admin -> Users -> Manage.

## 5. Publish from Visual Studio

1. Right-click the **PharmaDesk** project (not PharmaDesk.Tests) -> **Publish** -> **Azure** -> **Azure App Service (Windows)**.
2. Sign in, choose your web app, Finish.
3. **Show all settings**: Configuration `Release`, Deployment mode **Self-contained**, Target runtime **win-x86**.
   Self-contained means .NET 9 is sent together with the app.
4. If Visual Studio asks about the database connection or migrations, leave them off: the app creates its tables itself.
5. Click **Publish**. The first start takes a minute or two, because the tables and the demo data are created.

## 6. Check the live site

1. Log in as admin with the new password. The password from the README must NOT work.
2. Place an order with a prescription, approve it as pharmacist, send it out as staff.
3. Add a medicine with a picture and look at it on the home page.

## If something is wrong

- **"HTTP Error 500.30"**: the app could not start. Usually a password setting is missing or too weak, or the connection
  string is wrong. The exact reason is in the web app -> **Diagnose and solve problems** -> **Application Event Logs**.
- **Very slow first page**: the free site and database sleep when nobody uses them. Open the site a few minutes before showing it.
- **The site stops for the day**: the free plan has 60 CPU minutes a day. It starts again the next day,
  or change the plan to Basic B1 for a short time (this uses your credit).
