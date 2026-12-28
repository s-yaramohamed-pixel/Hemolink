# HemoLink

A blood bank management system for a network of blood centres and hospitals. Built as the Introduction to Databases course project at Zewail City of Science and Technology.

## The problem

Blood is perishable and time-critical. A hospital facing an emergency cannot see what is available at the centres around it, while elsewhere in the same city usable units reach their expiry date and are discarded. HemoLink makes the network's inventory visible in real time, matches a request against units that are actually compatible with the recipient, and keeps cold-chain integrity auditable from donation to transfusion.

## What it does

**Donors and donations**
- Donor registry with ABO/Rh group, contact details and eligibility status
- Donation sessions that record blood pressure, haemoglobin and collected volume, and defer a donor with a reason when the readings do not allow a donation
- Donor eligibility tracked against the date of the last successful donation
- Points awarded per donation, redeemable as vouchers and rewards

**Blood units and safety**
- Every unit carries a barcode, a component type, an extraction date and an expiry date derived from that component's standard shelf life
- Viral screening assay per unit (HIV, HBV, HCV, syphilis) with an overall certification result
- Units start in quarantine and only become available once screened
- Cold storage units hold a target temperature, a current temperature and a capacity, and every reading is logged
- A database trigger quarantines affected units automatically the moment a storage unit drifts more than 2 °C from its target

**Requests and matching**
- Hospitals and physicians raise requisitions with an urgency tier (stat trauma, urgent surgical, routine)
- The matching query returns compatible units for the recipient's group, ordering an exact ABO/Rh match first and then by the soonest expiry, so the oldest usable unit is used before it is wasted
- Crossmatch records capture the method, the agglutination observed and the compatibility result
- A requisition moves to fulfilled or partial automatically as crossmatches are recorded against it

**Logistics**
- Transfer shipments between a dispatch centre and a destination hospital, with a transport cooler barcode and dispatch and delivery timestamps
- Storage unit status and occupancy across the network
- Map data for the live network view

**Reporting**
- Live stock by group, by centre and by status
- Units expiring within five and within seven days
- Pending requisitions, disposal by component type, requisition outcomes by urgency tier
- Top donors by points

**Access**
- Role-based accounts for administrators, staff, hospitals and physicians
- A separate donor portal with its own middleware guard, so a donor account cannot reach staff endpoints
- Password hashing with PBKDF2 and a per-user salt
- Bilingual interface (Arabic and English) with light and dark themes

## Database design

Nineteen tables in SQL Server, normalised around the donation-to-transfusion chain.

| Area | Tables |
| --- | --- |
| Network | `Blood_Center`, `Hospital_Facility`, `Physician` |
| People | `Donor`, `App_User` |
| Donation | `Donation_Encounter`, `Component_Type` |
| Units | `Blood_Unit`, `Viral_Screening_Assay`, `Storage_Unit`, `Temperature_Log` |
| Requests | `Blood_Requisition`, `Crossmatch_Record` |
| Movement | `Transfer_Shipment` |
| Engagement | `Reward`, `Voucher`, `Emergency_Alert`, `Appointment` |

Integrity is enforced in the schema rather than in application code: foreign keys throughout, `CHECK` constraints on ABO group, Rh factor, gender and unit status, `UNIQUE` constraints on national ID, licence number and unit barcode, and identity primary keys.

Two database objects carry business logic:

- **`vw_Inventory`** joins units to their component, donor and centre, and computes `Days_Left` from the expiry date, so every inventory screen and report reads from one definition of what is in stock and how long it has left.
- **`trg_TempBreach`** fires on an update to a storage unit's temperature. If the reading is more than 2 °C from target, it moves every available or reserved unit in that unit to quarantine, marks the storage unit as breached, and writes the reading to `Temperature_Log`. A cold-chain failure cannot leave blood on the shelf as available, even if no one is watching the screen.

## Tech stack

- **Backend:** ASP.NET Core (.NET 11) minimal APIs in C#
- **Database:** SQL Server via `Microsoft.Data.SqlClient`
- **Frontend:** a single-page interface in `wwwroot/index.html` (HTML, CSS, JavaScript), bilingual, no framework
- **Security:** PBKDF2 password hashing with per-user salt, role separation enforced in middleware

## Running it

The database builds itself.

1. Make sure SQL Server is installed and running locally.
2. Double-click `Run_HemoLink.bat`, or open `HemoLink.sln` in Visual Studio and run the project.
3. On first run the application creates the `HemoLinkApp` database from `schema.sql`, including sample data.
4. Sign in with `admin` / `Admin@123` and change the password.

## Project structure

```
Program.cs                          start-up: services, middleware, route groups
Data/Db.cs                          the two SQL helpers, Q for SELECT and S for commands
Data/DatabaseBootstrap.cs           locates SQL Server and builds the database from schema.sql
Security/Accounts.cs                PBKDF2 hashing and user creation
Common/Helpers.cs                   JSON readers and SQL error handling
Middleware/DonorAccessMiddleware    keeps donor accounts away from staff endpoints
Endpoints/AuthEndpoints.cs          login, logout, sign-up, password change, lookups
Endpoints/AdminEndpoints.cs         users, hospitals, shipments, rewards
Endpoints/ReportEndpoints.cs        dashboard and statistical reports
Endpoints/InventoryEndpoints.cs     inventory, unit status, virus screening
Endpoints/DonorEndpoints.cs         donors and donation sessions with eligibility rules
Endpoints/RequisitionEndpoints.cs   blood requests, compatible-unit matching, reservation
Endpoints/LogisticsEndpoints.cs     shipments, cold storage, temperature updates, centres map
Endpoints/PortalEndpoints.cs        donor portal: points, rewards, vouchers, emergency alerts
Endpoints/AppointmentEndpoints.cs   donation slots and bookings
Endpoints/NetworkEndpoints.cs       data for the live network page
wwwroot/index.html                  the whole interface, Arabic and English, light and dark
schema.sql                          tables, view, trigger, sample data, first admin
Queries.sql                         every query the application issues
```

## Notes

This is a course project. All donors, units, hospitals and shipments in the sample data are fictional. It is not a certified medical system and is not intended for clinical use.
