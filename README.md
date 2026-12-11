Practicing .NET with CQRS architectural pattern. No vibe coding here, I have 8 years experience in Angular and spent the past year working on .NET bugs. Will be using AI only in ASK mode. Will update README over time.

## Description
BudgetApp is an enterprise-inspired personal finance application that combines secure authentication, AI-assisted transaction categorization, and advanced financial analytics. Built using ASP.NET Core, React, TypeScript, PostgreSQL, CQRS architecture, and JWT/MFA authentication, the platform allows users to upload and analyze financial statements, manage budgets, track savings goals, monitor investments, and visualize spending patterns through D3.js dashboards. Intelligent recommendations, automated reporting, budget alerts, and historical trend analysis help users make data-driven financial decisions while maintaining privacy through statement sanitization and secure data handling.

## Tech Stack
ASP.NET Core Web API

CRQS Pattern

MediatR

Entity Framework Core

PostgreSQL

JWT Authentication + MFA

## Features

### Authentication
User Registration, 
User Login, 
Multi-Factor Authentication (MFA), 
JWT-based session management, 
### Statement Management, 
Statement Upload Portal, 
Upload Processing Status, 
AI Categorization Review Screen, 
Transaction Verification Workflows
### Transaction Management
Transaction List View, 
Manual Transaction Entry, 
Transaction Editing, 
Category Management
### Financial Dashboards
Spending by Category (Pie Chart), 
Income vs Spending Flow (Sankey Diagram), 
Savings Goal Progress, 
Historical Spending Trends, 
Budget Utilization Reports, 
Investment Performance Tracking, 
Savings Account Interest Tracking, 
### Budget Planning
Weekly Budgeting, 
Bi-Weekly Budgeting, 
Monthly Budgeting, 
Aggressive Savings Strategy, 
Normal Savings Strategy, 
Low Savings Strategy, 
Budget Alert Notifications


## Endpoints

## Authentication

| Endpoint | Description |
|-----------|-------------|
| POST /api/auth/register | Register a new user account |
| POST /api/auth/login | Authenticate user and issue tokens |
| POST /api/auth/login/mfa | Verify an MFA code and complete login |
| POST /api/auth/refresh | Refresh access token using refresh token |
| POST /api/auth/logout | Revoke session and clear refresh token |
| GET /api/auth/session | Check for an active restorable session |
| POST /api/auth/mfa/setup | Start MFA enrollment and return the secret and otpauth URI (requires MFA enrollment token) |
| POST /api/auth/mfa/confirm | Confirm MFA enrollment with a valid code, enable MFA, and start the first session (requires MFA enrollment token) |
## Profile

| Endpoint | Description |
|-----------|-------------|
| GET /api/profile | Retrieve the authenticated user's profile |
| PUT /api/profile | Update the authenticated user's profile |

