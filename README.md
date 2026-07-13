# Kaifac Salon Management Software

Centralized, multi-country salon management platform designed for India and Kuwait.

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
- Multi-branch management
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
- Admin Panel: React
- POS: React
- Mobile Apps: Flutter with GetX
- Architecture: Modular Clean Architecture

## Development Rule

The approved requirement document and reviewed database design are the source of truth. Before adding a module, existing routes, entities, tables, APIs, permissions, and navigation must be audited to prevent duplicate implementation.

Multi-country, multi-branch, role-based access, configurable modules, payments, tax, languages, audit, outbox, idempotency, and shared notification foundations are included from Phase 1.
