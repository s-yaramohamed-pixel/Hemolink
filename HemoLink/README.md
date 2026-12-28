# HemoLink

Run: double-click Run_HemoLink.bat, or open HemoLink.sln in Visual Studio and press the green arrow.
The database (HemoLinkApp) is created automatically on first run from schema.sql.
First admin: admin / Admin@123 (change it after signing in).

## Code structure

Program.cs                         start-up only: services, middleware, route groups
Data/Db.cs                         the two SQL helpers (Q for SELECT, S for commands)
Data/DatabaseBootstrap.cs          finds SQL Server and builds the database from schema.sql
Security/Accounts.cs               password hashing (PBKDF2 + salt) and user creation
Common/Helpers.cs                  JSON readers and SQL error handling
Middleware/DonorAccessMiddleware   keeps donor accounts away from staff endpoints
Endpoints/AuthEndpoints.cs         login, logout, sign up, change password, lookups
Endpoints/AdminEndpoints.cs        users, hospitals, shipments, rewards (admin only)
Endpoints/ReportEndpoints.cs       dashboard and statistical reports
Endpoints/InventoryEndpoints.cs    inventory (earliest expiry first), unit status, virus screening
Endpoints/DonorEndpoints.cs        donors and donation sessions with eligibility rules
Endpoints/RequisitionEndpoints.cs  blood requests, compatible-unit matching, reservation
Endpoints/LogisticsEndpoints.cs    shipments, cold storage, temperature updates, centers map
Endpoints/PortalEndpoints.cs       donor portal: points, rewards, vouchers, emergency alerts
Endpoints/AppointmentEndpoints.cs  donation slots and bookings
Endpoints/NetworkEndpoints.cs      data for the Live network page
wwwroot/index.html                 the whole interface (Arabic and English, light and dark)
schema.sql                         tables, view, trigger, sample data, first admin
