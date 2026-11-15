# CodeScoutWeb — Local IIS Server Deployment Guide
**Course:** Enterprise Web Application Development (PUCIT)  
**Deliverable:** Submission 2  
**Student:** Muhammad Faraz Tariq / Arslan Ahmad (Roll No: **BSEF24M529**)  
**Framework:** ASP.NET Core MVC (.NET 10.0) | Dapper ORM | SQLite | AspNetCoreModuleV2  

---

## 1. Architectural Overview

In ASP.NET Core, IIS acts as an **In-Process Reverse Proxy / Native Host Server**. Unlike legacy ASP.NET 4.x (.NET Framework), ASP.NET Core does not run inside the legacy CLR worker process (`w3wp.exe` with managed runtime). Instead:
1. The IIS native module (`AspNetCoreModuleV2`) loads the .NET 10 CLR runtime directly inside `w3wp.exe` in **In-Process Mode**.
2. HTTP requests hit IIS port `8080` (or `80`), bypass legacy pipeline overhead, and route directly into ASP.NET Core Kestrel/Middleware.
3. Database queries execute via **Dapper v2.1** micro-ORM directly against `codescout.db` in the application root.

---

## 2. Prerequisites Checklist

Before configuring IIS on Windows, ensure the following are installed:
1. **Internet Information Services (IIS):**
   - Press `Win + R`, type `optionalfeatures.exe`, press Enter.
   - Check **Internet Information Services** -> **Web Management Tools** (IIS Management Console) and **World Wide Web Services** (Application Development Features).
2. **.NET 10 Hosting Bundle (Windows Server Hosting):**
   - Download and install the [.NET 10 Hosting Bundle](https://dotnet.microsoft.com/download/dotnet/10.0).
   - This registers `AspNetCoreModuleV2` inside IIS.
   - Verify installation in PowerShell:
     ```powershell
     Get-WebConfigurationProperty -PSPath "MACHINE/WEBROOT/APPHOST" -Filter "system.webServer/globalModules" -Name "Collection" | Where-Object { $_.Name -eq "AspNetCoreModuleV2" }
     ```

---

## 3. Automated 1-Click Publication

A custom automated publish script is provided in the `CodeScoutWeb` folder. Run it via PowerShell:

```powershell
cd c:\Users\User\OneDrive\Desktop\Web\CodeScout\CodeScoutWeb
powershell -ExecutionPolicy Bypass -File .\publish-iis.ps1
```

This command executes:
- `dotnet publish -c Release -o bin\Release\net10.0\publish`
- Copies the pre-configured `web.config` into the publish root.
- Generates the `logs/` directory for IIS stdout telemetry.

**Physical Output Directory:**
```
c:\Users\User\OneDrive\Desktop\Web\CodeScout\CodeScoutWeb\bin\Release\net10.0\publish
```

---

## 4. Step-by-Step IIS Configuration (IIS Manager GUI)

### Step 4.1: Create Dedicated Application Pool
1. Open **IIS Manager** (`Win + R` &rarr; `inetmgr` &rarr; Enter).
2. In the left **Connections** pane, click **Application Pools**.
3. In the right pane, click **Add Application Pool...**:
   - **Name:** `CodeScoutPool`
   - **.NET CLR Version:** Select **`No Managed Code`** *(CRITICAL: ASP.NET Core manages its own runtime)*
   - **Managed pipeline mode:** `Integrated`
4. Click **OK**.

### Step 4.2: Add the Website
1. In the left pane, right-click **Sites** &rarr; **Add Website...**:
   - **Site name:** `CodeScoutWeb`
   - **Application pool:** Select `CodeScoutPool`
   - **Physical path:** Browse to:
     `C:\Users\User\OneDrive\Desktop\Web\CodeScout\CodeScoutWeb\bin\Release\net10.0\publish`
   - **Binding:**
     - **Type:** `http`
     - **IP address:** `All Unassigned`
     - **Port:** `8080` (or `5031`)
2. Click **OK**.

### Step 4.3: Configure Folder Permissions (For SQLite Database)
Because SQLite creates and writes to `codescout.db` during runtime (User auth + Service CRUD):
1. Open Windows File Explorer and navigate to:
   `C:\Users\User\OneDrive\Desktop\Web\CodeScout\CodeScoutWeb\bin\Release\net10.0\publish`
2. Right-click the `publish` folder &rarr; **Properties** &rarr; **Security** tab.
3. Click **Edit...** &rarr; **Add...**:
   - Enter `IIS_IUSRS` and click **Check Names**, then **OK**.
   - Check **Modify**, **Read & execute**, **List folder contents**, and **Write**.
   - Click **Apply**, then **OK**.
4. *(Optional for anonymous users)* Repeat and add `IUSR` with Read & Execute permissions.

---

## 5. Verification & Live Testing

1. Open your web browser and navigate to:
   **`http://localhost:8080`**
2. **Features to Demonstrate to Evaluators / Teachers:**
   - **Home / Overview Page:** Responsive Bootstrap 5 UI displaying Roslyn AST architecture.
   - **User Sign In / Sign Up (Identity):**
     - Go to `http://localhost:8080/Account/Login`
     - Sign in using pre-seeded test credentials:
       - **Email:** `arslan@codescout.io`
       - **Password:** `Admin123!`
     - Or register a new account at `/Account/Register` (verifies Dapper password hashing and Cookie authentication session).
   - **Dashboard Microservice CRUD (Dapper ORM):**
     - Go to `http://localhost:8080/Dashboard`
     - View all registered services (Read via `connection.QueryAsync`).
     - Click **Register Microservice** &rarr; Add new service (Create via `connection.ExecuteScalarAsync`).
     - Click **Edit** on a service &rarr; Update status/route (Update via `connection.ExecuteAsync`).
     - Click **Delete** &rarr; Confirm deletion (Delete via `connection.ExecuteAsync`).
   - **Partial Views:** Inspect source to verify modular rendering of `_Navbar.cshtml`, `_Footer.cshtml`, `_AlertMessages.cshtml`, and `_ServiceRow.cshtml`.

---

## 6. Alternative: Visual Studio 1-Click Launch via IIS Express

If evaluating directly inside Visual Studio / JetBrains Rider without full local IIS:
1. Open `CodeScout.slnx` or `CodeScoutWeb.csproj` in Visual Studio.
2. In the top run/debug dropdown, select **IIS Express**.
3. Press `F5` or `Ctrl + F5`.
4. Visual Studio automatically launches IIS Express at `http://localhost:5031`.

---

## 7. Troubleshooting Common IIS Errors

| Error Code | Root Cause | Immediate Resolution |
| :--- | :--- | :--- |
| **HTTP Error 500.19** | `AspNetCoreModuleV2` missing in IIS | Install the [.NET 10 Hosting Bundle](https://dotnet.microsoft.com/download/dotnet/10.0) and run `iisreset` in elevated CMD. |
| **HTTP Error 500.30** | ASP.NET Core In-Process process startup failure | Check `bin\Release\net10.0\publish\logs\stdout*.log` for unhandled C# startup exceptions. Verify SQLite database file path. |
| **HTTP Error 502.5** | Process failure / wrong CLR version | Ensure Application Pool `.NET CLR Version` is set to **No Managed Code**. |
| **SQLite Read-Only Error** | Insufficient write permissions on `publish` folder | Grant `IIS_IUSRS` **Modify** and **Write** permissions on the publish directory (see Section 4.3). |
| **Port Conflict** | Port 8080 already in use | Change port in IIS Site Bindings to `8085` or `5031`. |
