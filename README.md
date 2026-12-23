# 🏥 CareDesk — Clinic Appointment, Patient Records & Prescription Management System

> 🚧 **Status: Work in Progress (Active Development)**
> This project is currently being built step by step with a focus on clean N-Tier architecture, raw SQL / ADO.NET & Dapper data access, relational database design, automated testing, and modern ASP.NET Core MVC practices.

---

## 🏗️ Architecture

CareDesk follows a strict **N-Tier Architecture** with one-way dependency flow:

```text
CareDesk.WebUI  ──►  CareDesk.Business  ──►  CareDesk.DataAccess  ──►  CareDesk.Entities
                                                                             ▲
CareDesk.Tests  ─────────────────────────────────────────────────────────────┘
```

---

## 🛠️ Tech Stack

- **Backend:** .NET 10, C#, ASP.NET Core MVC (Razor), N-Tier Architecture, SOLID, Result Pattern
- **Data Access:** ADO.NET (`Microsoft.Data.SqlClient`), Dapper (Multi-Mapping & Stored Procedures), Repository & Unit of Work (Transactions)
- **Database:** Microsoft SQL Server (MSSQL) — Normalization, FK/Unique/Check Constraints, Filtered Unique Index (double-booking prevention), Stored Procedures
- **Infrastructure & Security (In Progress):** In-Memory Caching, Serilog, Custom Middleware & Global Exception Handling, ASP.NET Core Identity (Role-Based Access)
- **Frontend (Planned):** Razor Views, HTML5, CSS3, Modern JavaScript (ES6+ & Fetch API)
- **Testing:** xUnit, Moq (AAA Pattern, `[Fact]` & `[Theory]`)

---

## 📌 Development Progress

- [x] **Phase 1:** Solution structure & 4-tier N-Tier architecture + Domain Entities (`CareDesk.Entities`)
- [x] **Phase 2:** MSSQL relational schema, constraints, Filtered Unique Index, Stored Procedure & seed data
- [x] **Phase 3:** Data Access layer (`SqlConnectionFactory`, `UnitOfWork`, ADO.NET & Dapper repositories)
- [x] **Phase 4:** Business layer (Domain validation, `ServiceResult`, `IMemoryCache`, Unit of Work transactions)
- [x] **Phase 5:** Automated Unit Tests (`CareDesk.Tests` — 22 passing xUnit + Moq tests)
- [ ] **Phase 6:** Logging (Serilog), Custom Middleware / Global Exception Handling & ASP.NET Core Identity
- [ ] **Phase 7:** Web UI (Role-based dashboards, CRUD screens, Fetch API dynamic appointment booking, prescriptions & density reports)

---

## 🧪 Running Tests

```bash
dotnet test
```
