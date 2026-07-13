# Kaifac Salon Management Software

Enterprise salon management system for one client and one salon deployment. The schema remains India/Kuwait-aware and branch-ready so the real salon can use the correct country, currency, time-zone, language, payment, tax, and operational rules.

## Current Working Flow

```text
Foundation migration and catalogs
→ One-time salon setup
→ Owner email/phone login
→ Signed JWT session
→ Protected React admin dashboard
```

The admin frontend now drives setup and authentication through the real backend APIs. Postman and `.http` requests are retained only for focused debugging.

## Approved Scope

- Customer management
- Appointment and walk-in visit management
- Multiple services per customer visit
- One or multiple employees per service
- One combined invoice with employee-wise commission
- Point of sale
- Employee management
- Inventory and purchase management
- Service, membership, loyalty, and package management
- Reports
- Branch-ready management
- Marketing and notifications
- Customer mobile application
- Owner dashboard
- English, Arabic, Hindi, and future language support
- Country, currency, decimal-digit, time-zone, tax, payment, module, and permission settings

## Technology Stack

- Backend: ASP.NET Core 8 Web API
- Database: Microsoft SQL Server
- Database Management: SQL Server Management Studio
- ORM: Entity Framework Core 8
- Admin Panel: React 19 + TypeScript + Vite
- POS: React
- Mobile Apps: Flutter with GetX
- Architecture: Modular Clean Architecture

## Start Backend and Admin Together

From the repository root:

```powershell
.\scripts\start-development.ps1
```

This starts:

```text
Backend: https://localhost:7001
Admin:   http://localhost:5173
```

The root `.env` must include:

```env
Cors__AllowedOrigins__0=http://localhost:5173
```

## Verify the Full Development Build

```powershell
.\scripts\verify-development.ps1
```

This restores and builds the backend, installs frontend packages, runs frontend linting, and creates the production frontend bundle.

## Development Rule

The reviewed requirement and database design are the source of truth. Before adding a module, existing routes, entities, tables, APIs, permissions, frontend navigation, shared components, and API contracts must be audited to prevent duplicate implementation.

New frontend modules must reuse the existing admin shell, centralized API client, verified session provider, route guards, design tokens, and premium component styling.
