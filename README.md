# \# Industrial Maintenance Management System (IMMS)

# 

# !\[.NET](https://img.shields.io/badge/.NET-10-512BD4)

# !\[C#](https://img.shields.io/badge/C%23-Programming-239120)

# !\[Database](https://img.shields.io/badge/Database-SQLite-003B57)

# !\[Docker](https://img.shields.io/badge/Docker-Supported-2496ED)

# !\[Status](https://img.shields.io/badge/Project-Completed-success)

# 

# \## Overview

# 

# The Industrial Maintenance Management System (IMMS) is a

# full-stack web application designed to simplify industrial

# equipment management and maintenance operations.

# 

# The system enables administrators to manage equipment,

# create maintenance work orders, assign technicians and

# monitor operational performance.

# 

# Technicians can manage assigned work orders, update

# maintenance progress and document completed activities.

# 

# Developed as a final degree project for the .NET System

# Development programme at Medieinstitutet.

# 

# \## Application Preview

# 

# !\[Administrator Dashboard](docs/screenshots/admin-dashboard.png)

# 

# \## Key Features

# 

# \- Industrial asset management with CRUD functionality.

# \- Preventive and corrective maintenance.

# \- Work order creation and technician assignment.

# \- Priority and status management.

# \- Role-based authentication and authorization.

# \- Administrator and technician dashboards.

# \- Maintenance history and completion notes.

# \- Search and filtering.

# \- Concurrent update protection.

# \- Automated testing and continuous integration.

# \- Docker containerization with persistent database storage.

# 

# \## Screenshots

# 

# \### Asset Management

# 

# Manage industrial equipment, locations, categories

# and operational statuses.

# 

# !\[Asset Management](docs/screenshots/asset-management.png)

# 

# \### Work Order Management

# 

# Create, assign, prioritize and monitor maintenance

# work orders.

# 

# !\[Work Orders](docs/screenshots/work-orders.png)

# 

# \### Work Order Details

# 

# Access maintenance information, priority, status

# and work order documentation.

# 

# !\[Work Order Details](docs/screenshots/work-order-details.png)

# 

# \### Technician Dashboard

# 

# Monitor assigned maintenance activities, upcoming

# tasks and overdue work orders.

# 

# !\[Technician Dashboard](docs/screenshots/technician-dashboard.png)

# 

# \### Maintenance History

# 

# Review completed maintenance activities and

# maintenance performance indicators.

# 

# !\[Maintenance History](docs/screenshots/maintenance-history.png)

# 

# \### Authentication

# 

# User authentication with role-based access control.

# 

# !\[Login](docs/screenshots/login.png)

# 

# \## Technology Stack

# 

# | Category | Technology |

# |---|---|

# | Language | C# |

# | Framework | .NET 10 |

# | Backend | ASP.NET Core MVC |

# | Frontend | Razor, HTML, CSS, JavaScript, Bootstrap |

# | Database | SQLite |

# | ORM | Entity Framework Core |

# | Authentication | ASP.NET Core Identity |

# | Testing | xUnit, WebApplicationFactory |

# | Code Coverage | Coverlet, ReportGenerator |

# | CI | GitHub Actions |

# | Containerization | Docker, Docker Compose |

# | Project Management | GitHub Projects |

# | Version Control | Git, GitHub |

# 

# \## Architecture

# 

# The application follows the Model-View-Controller

# architectural pattern.

# 

# &#x20;   Presentation Layer

# &#x20;   Razor Views / Bootstrap / JavaScript

# &#x20;               |

# &#x20;               v

# &#x20;   Application Layer

# &#x20;   Controllers / Services / ViewModels

# &#x20;               |

# &#x20;               v

# &#x20;   Data Access Layer

# &#x20;   Entity Framework Core

# &#x20;               |

# &#x20;               v

# &#x20;   SQLite Database

# 

# Authentication and authorization are managed through

# ASP.NET Core Identity.

# 

# \## User Roles

# 

# | Functionality | Administrator | Technician |

# |---|---|---|

# | View equipment | Yes | Yes |

# | Manage equipment | Yes | No |

# | Create work orders | Yes | No |

# | Assign technicians | Yes | No |

# | View all work orders | Yes | No |

# | View assigned work orders | Yes | Yes |

# | Update permitted work order statuses | Yes | Yes |

# | Cancel work orders | Yes | No |

# | View maintenance history | All records | Assigned records |

# 

# Newly registered users receive the Technician role.

# 

# \## Work Order Lifecycle

# 

# &#x20;   Open --> In Progress --> Completed

# &#x20;     |           |

# &#x20;     +-----------+--> Cancelled

# 

# Only administrators can cancel active work orders.

# 

# Completion notes are required when completing

# a work order.

# 

# \## Getting Started

# 

# \### Prerequisites

# 

# \- .NET 10 SDK

# \- Git

# \- Visual Studio with ASP.NET development support

# &#x20; (recommended)

# \- Docker Desktop (optional)

# 

# \### Clone the Repository

# 

# &#x20;   git clone https://github.com/Jennani1/industrial-maintenance-management-system.git

# 

# &#x20;   cd industrial-maintenance-management-system

# 

# \### Configure and Run Locally

# 

# Restore dependencies:

# 

# &#x20;   dotnet restore

# 

# Navigate to the web application:

# 

# &#x20;   cd src/MaintenanceManagement.Web

# 

# Configure administrator credentials:

# 

# &#x20;   dotnet user-secrets set "Admin:Email" "admin@imms.local"

# 

# &#x20;   dotnet user-secrets set "Admin:Password" "YourOwnSecurePassword123!"

# 

# Replace the example password with your own secure password.

# 

# Start the application:

# 

# &#x20;   dotnet run --launch-profile https

# 

# Open the address displayed in the terminal.

# 

# Database migrations are applied automatically in

# the Development environment.

# 

# \### Running with Visual Studio

# 

# 1\. Open IndustrialMaintenanceManagementSystem.slnx.

# 2\. Set MaintenanceManagement.Web as the startup project.

# 3\. Configure administrator credentials using User Secrets.

# 4\. Build the solution.

# 5\. Press F5.

# 

# \## Running with Docker

# 

# Create a .env file in the repository root:

# 

# &#x20;   IMMS\_ADMIN\_EMAIL=admin@imms.local

# &#x20;   IMMS\_ADMIN\_PASSWORD=YourOwnSecurePassword123!

# 

# Replace the example password with your own secure password.

# 

# Start the application:

# 

# &#x20;   docker compose up --build -d

# 

# Open:

# 

# &#x20;   http://localhost:8080

# 

# Stop the application:

# 

# &#x20;   docker compose down

# 

# The SQLite database is stored in a persistent Docker

# volume and remains available after container recreation.

# 

# Do not use docker compose down -v unless you intend

# to delete the stored database.

# 

# \## Testing and Quality Assurance

# 

# The project includes:

# 

# \- Unit tests.

# \- Integration tests.

# \- Authentication and authorization tests.

# \- Database isolation tests.

# \- Concurrent update tests.

# \- Developer-led user acceptance testing.

# \- Manual accessibility testing.

# \- Docker persistence testing.

# 

# Run all automated tests from the repository root:

# 

# &#x20;   dotnet test

# 

# GitHub Actions automatically builds the application

# and executes automated tests.

# 

# \### Documentation

# 

# \- \[User Acceptance Test Protocol](docs/UAT-Test-Protocol.md)

# \- \[Bug Fix Report](docs/Bug-Fix-Report.md)

# 

# The bug-fix report documents follow-up verification

# and limitations identified during testing.

# 

# \## Security and Accessibility

# 

# \### Security

# 

# \- ASP.NET Core Identity.

# \- Role-based and resource-level authorization.

# \- Password hashing and complexity requirements.

# \- Account lockout.

# \- Anti-forgery protection.

# \- Server-side input validation.

# \- Local return URL validation.

# \- Credential management through User Secrets

# &#x20; and environment variables.

# \- Concurrent update protection for work order

# &#x20; status and technician assignment.

# 

# \### Accessibility

# 

# WCAG 2.2 Level AA was used as a development target.

# 

# Implemented improvements include keyboard navigation,

# visible focus indicators, accessible form labels,

# improved color contrast and responsive layouts.

# 

# Formal accessibility conformance has not been certified.

# 

# \## Project Management

# 

# The project was organized into three two-week sprints

# using an agile development approach.

# 

# | Sprint | Focus | Story Points |

# |---|---|---:|

# | Sprint 1 | Application Foundation | 16/16 |

# | Sprint 2 | Core Maintenance Functionality | 16/16 |

# | Sprint 3 | Quality Assurance and Delivery | 16/16 |

# | Total | Completed Development Backlog | 48/48 |

# 

# \- 3 completed sprints.

# \- 21 completed development activities.

# \- 100% of the refined development backlog completed.

# 

# Story points are based on the sprint planning and

# development tracking.

# 

# !\[GitHub Projects](docs/screenshots/activity-board.png)

# 

# \## Known Limitations

# 

# This application is an academic project designed

# for local development and demonstration.

# 

# \- Email confirmation is not enforced.

# \- Technician registration is publicly available.

# \- Separate user administration is not implemented.

# \- Automated recurring maintenance scheduling

# &#x20; is not implemented.

# \- Maintenance history is not an immutable audit log.

# \- Concurrent update protection covers selected fields.

# \- Large datasets are not optimized through pagination.

# \- Production deployment is outside the current scope.

# \- Historical database files remain in earlier Git

# &#x20; commits and have not been fully reviewed.

# 

# \## Future Improvements

# 

# \- Automated preventive maintenance scheduling.

# \- User administration.

# \- Email notifications and reminders.

# \- Equipment QR codes.

# \- Advanced maintenance analytics.

# \- Exportable maintenance reports.

# \- Comprehensive audit logging.

# \- Production deployment and monitoring.

# 

# \## Author

# 

# \*\*Adam Jennani\*\*

# 

# .NET System Development

# 

# Medieinstitutet | 2026

# 

# \## About This Project

# 

# Developed as a final degree project to demonstrate

# practical skills in full-stack .NET development,

# software architecture, relational databases,

# authentication, automated testing, accessibility,

# containerization and agile project management.

