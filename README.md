# industrial-maintenance-management-system



\# Industrial Maintenance Management System (IMMS)



\## Project Overview



The Industrial Maintenance Management System (IMMS) is a

web-based Computerized Maintenance Management System (CMMS)

designed to support industrial maintenance operations.



The application enables organizations to manage industrial

equipment, create maintenance work orders, assign technicians,

monitor maintenance activities and access maintenance history

through a centralized platform.



The system was developed as a final degree project for the

.NET System Development programme at Medieinstitutet.



\## Project Information



| Information | Details |

|---|---|

| Project | Industrial Maintenance Management System |

| Abbreviation | IMMS |

| Developer | Adam Jennani |

| Education | System Development .NET |

| Institution | Medieinstitutet |

| Year | 2026 |

| Development Methodology | Agile / Scrum |

| Project Duration | 6 weeks |

| Planned Story Points | 48 |



\## Project Objectives



\- Centralize industrial equipment information.

\- Improve maintenance planning and coordination.

\- Support preventive and corrective maintenance.

\- Provide role-based access to maintenance operations.

\- Improve visibility of maintenance performance.

\- Maintain accessible and structured maintenance records.



\## Main Features



\### Asset Management



\- Create, view, update and delete industrial assets.

\- Unique asset identification numbers.

\- Equipment categorization and location management.

\- Equipment status management.

\- Search and filtering.

\- Input validation.



\### Work Order Management



\- Create and manage maintenance work orders.

\- Preventive and corrective maintenance types.

\- Technician assignment.

\- Priority management.

\- Due date management.

\- Work order status management.

\- Completion notes.

\- Concurrent update protection for status and assignment.



\### Work Order Lifecycle



Open -> In Progress -> Completed



Administrators can also cancel active work orders.



Completed and cancelled work orders cannot be modified

through the standard editing workflow.



\### Administrator Dashboard



\- Equipment overview.

\- Work order statistics.

\- Active and overdue maintenance activities.

\- Unassigned work orders.

\- Maintenance completion rate.

\- Upcoming preventive maintenance.

\- Recent work orders.



\### Technician Dashboard



\- Assigned work orders.

\- Personal maintenance statistics.

\- High-priority maintenance activities.

\- Upcoming maintenance activities.

\- Overdue work orders.

\- Recently completed maintenance activities.



\### Maintenance History



\- Completed maintenance records.

\- Search and filtering.

\- Equipment-specific maintenance history.

\- Maintenance type filtering.

\- Date range filtering.

\- Completion notes.

\- Role-based access to maintenance records.



\## User Roles



| Functionality | Administrator | Technician |

|---|---|---|

| Administrator dashboard | Yes | No |

| Technician dashboard | No | Yes |

| View assets | Yes | Yes |

| Manage assets | Yes | No |

| Create work orders | Yes | No |

| Edit work orders | Yes | No |

| Assign technicians | Yes | No |

| View all work orders | Yes | No |

| View assigned work orders | Yes | Yes |

| Update permitted work order statuses | Yes | Yes |

| Cancel work orders | Yes | No |

| View maintenance history | All records | Assigned records |



Newly registered users receive the Technician role.



\## Technology Stack



| Technology | Purpose |

|---|---|

| C# | Programming language |

| .NET 10 | Application framework |

| ASP.NET Core MVC | Web application architecture |

| Razor | Server-side views |

| Entity Framework Core | Object-relational mapping |

| SQLite | Relational database |

| ASP.NET Core Identity | Authentication and authorization |

| Bootstrap | Responsive user interface |

| HTML5 | Page structure |

| CSS3 | Styling |

| JavaScript | Client-side functionality |

| xUnit | Automated testing |

| Coverlet | Code coverage |

| ReportGenerator | Coverage reporting |

| Git | Version control |

| GitHub | Source code management |

| GitHub Projects | Project management |

| GitHub Actions | Continuous integration |

| Docker | Application containerization |

| Docker Compose | Container configuration |



\## Application Architecture



The application follows the Model-View-Controller

architectural pattern.



&#x20;   User

&#x20;     |

&#x20;     v

&#x20;   ASP.NET Core MVC

&#x20;     |

&#x20;     +-- Controllers

&#x20;     +-- Views

&#x20;     +-- Models

&#x20;     +-- ViewModels

&#x20;     +-- Services

&#x20;     |

&#x20;     v

&#x20;   Entity Framework Core

&#x20;     |

&#x20;     v

&#x20;   SQLite Database



ASP.NET Core Identity provides authentication and

role-based authorization.



\## Repository Structure



&#x20;   industrial-maintenance-management-system/

&#x20;   |

&#x20;   +-- .github/

&#x20;   |   +-- workflows/

&#x20;   |

&#x20;   +-- docs/

&#x20;   |   +-- UAT-Test-Protocol.md

&#x20;   |   +-- Bug-Fix-Report.md

&#x20;   |

&#x20;   +-- src/

&#x20;   |   +-- MaintenanceManagement.Web/

&#x20;   |       +-- Areas/

&#x20;   |       +-- Controllers/

&#x20;   |       +-- Data/

&#x20;   |       +-- Models/

&#x20;   |       +-- Services/

&#x20;   |       +-- ViewModels/

&#x20;   |       +-- Views/

&#x20;   |       +-- wwwroot/

&#x20;   |       +-- Program.cs

&#x20;   |

&#x20;   +-- tests/

&#x20;   |   +-- MaintenanceManagement.Tests/

&#x20;   |

&#x20;   +-- Dockerfile

&#x20;   +-- .dockerignore

&#x20;   +-- compose.yaml

&#x20;   +-- .gitignore

&#x20;   +-- README.md

&#x20;   +-- IndustrialMaintenanceManagementSystem.slnx



\## Database Design



The database contains three primary business entities:



\- Assets

\- Work Orders

\- Users



User and role management is provided by ASP.NET Core Identity.



\### Entity Relationships



\- One asset can have multiple work orders.

\- One technician can be assigned multiple work orders.

\- One user can create multiple work orders.

\- Each work order belongs to one asset.

\- A work order can optionally be assigned to a technician.



Entity Framework Core migrations are used to manage

database schema changes.



Restrictive foreign key relationships protect related

maintenance records from unintended deletion.



\## Getting Started



\### Prerequisites



\- .NET 10 SDK

\- Visual Studio with ASP.NET and web development support

\- Git

\- Docker Desktop (optional)



\### 1. Clone the Repository



&#x20;   git clone https://github.com/Jennani1/industrial-maintenance-management-system.git



&#x20;   cd industrial-maintenance-management-system



\### 2. Restore Dependencies



&#x20;   dotnet restore



\### 3. Configure the Administrator Account



Navigate to the web application directory:



&#x20;   cd src/MaintenanceManagement.Web



Configure administrator credentials using .NET User Secrets:



&#x20;   dotnet user-secrets set "Admin:Email" "admin@imms.local"



&#x20;   dotnet user-secrets set "Admin:Password" "YourOwnSecurePassword123!"



Replace the example password with your own secure password.



Administrator credentials must not be committed to

source control.



\### 4. Run the Application



From the web application directory:



&#x20;   dotnet run --launch-profile https



Open the application using the address displayed in

the terminal.



The SQLite database is initialized automatically when

the application starts in the Development environment.



\### Running with Visual Studio



1\. Open IndustrialMaintenanceManagementSystem.slnx.

2\. Set MaintenanceManagement.Web as the startup project.

3\. Configure administrator credentials using User Secrets.

4\. Build the solution.

5\. Press F5 to start the application.



\## Running with Docker



Docker provides an alternative method of running the

application without installing the .NET SDK locally.



\### 1. Create an Environment File



Create a file named .env in the repository root.



Add the following variables:



&#x20;   IMMS\_ADMIN\_EMAIL=admin@imms.local

&#x20;   IMMS\_ADMIN\_PASSWORD=YourOwnSecurePassword123!



Replace the example password with your own secure password.



The .env file is excluded from version control.



\### 2. Build and Start the Container



&#x20;   docker compose up --build -d



\### 3. Access the Application



Open:



&#x20;   http://localhost:8080



\### 4. Stop the Application



&#x20;   docker compose down



\### 5. Restart the Application



&#x20;   docker compose up -d



\### Persistent Database Storage



The SQLite database is stored in a named Docker volume.



Application data remains available after the container

is stopped, removed and recreated.



Do not use the following command unless you intentionally

want to remove the stored database:



&#x20;   docker compose down -v



The Docker configuration is intended for local development

and demonstration.



\## Testing



The project includes automated and manual testing.



\### Unit Testing



Unit tests cover:



\- Work order status transitions.

\- Completion note validation.

\- Administrator dashboard calculations.

\- Technician dashboard calculations.

\- Maintenance history view model functionality.



\### Integration Testing



Integration tests cover:



\- Authentication and authorization.

\- Asset management.

\- Work order management.

\- Work order status updates.

\- Dashboard functionality.

\- Maintenance history.

\- Database isolation.

\- Concurrent work order updates.



Integration tests use isolated temporary SQLite databases

to prevent changes to the development database.



Authentication is simulated in the integration test

environment where required.



\### Run Automated Tests



From the repository root:



&#x20;   dotnet test



\### Generate Code Coverage



&#x20;   dotnet test --collect:"XPlat Code Coverage" --results-directory ./TestResults



\### Recorded Code Coverage



The following results were recorded during Sprint 3,

before the final development changes:



| Metric | Unit Testing | After Integration Testing |

|---|---|---|

| Line Coverage | 2.5% | 66.1% |

| Branch Coverage | 2.5% | 51.3% |



These figures represent historical measurements and

not a new measurement of the final codebase.



\### User Acceptance Testing



Developer-led user acceptance testing was conducted to

verify the main application workflows.



The documented test areas include:



\- Authentication.

\- Role-based access.

\- Asset management.

\- Work order management.

\- Technician assignment.

\- Maintenance history.

\- Dashboard functionality.

\- Database persistence.



The original UAT protocol should be read together with

the subsequent bug-fix report, which documents missing

historical test records and follow-up verification.



See:



\- \[UAT Test Protocol](docs/UAT-Test-Protocol.md)

\- \[Bug Fix Report](docs/Bug-Fix-Report.md)



\### Docker Testing



The following Docker workflows were verified:



\- Docker image creation.

\- Container startup.

\- Administrator authentication.

\- Application navigation.

\- Asset creation.

\- Database persistence after container recreation.



\## Accessibility



The application was developed with WCAG 2.2 Level AA

as an accessibility target.



Implemented improvements include:



\- Semantic HTML.

\- Keyboard navigation.

\- Visible keyboard focus indicators.

\- Improved color contrast.

\- Accessible form labels.

\- Accessible validation messages.

\- Responsive layouts.

\- Screen reader support improvements.

\- Skip navigation functionality.



Manual accessibility checks were conducted during Sprint 3.



Formal accessibility certification and comprehensive

WCAG conformance verification were outside the project scope.



\## Security



Implemented security measures include:



\- ASP.NET Core Identity authentication.

\- Role-based authorization.

\- Resource-level work order authorization.

\- Password hashing.

\- Password complexity requirements.

\- Account lockout.

\- Anti-forgery protection.

\- Server-side input validation.

\- Local return URL validation.

\- Administrator credential management through User Secrets

&#x20; and environment variables.

\- Concurrent update protection for work order status

&#x20; and technician assignment.

\- Exclusion of local databases and secret files from

&#x20; current version control.



\## Continuous Integration



GitHub Actions is used to automatically validate

application changes.



The continuous integration workflow includes:



1\. Repository checkout.

2\. .NET SDK configuration.

3\. Dependency restoration.

4\. Application build.

5\. Automated test execution.



Feature branches and pull requests were used throughout

the development process.



\## Development Methodology



The project was organized into three two-week sprints.



\### Sprint 1 - Application Foundation



\- Project initialization.

\- Continuous integration.

\- Application layout.

\- Database configuration.

\- User authentication.

\- Role-based authorization.

\- Asset management.



\### Sprint 2 - Core Maintenance Functionality



\- Work order management.

\- Maintenance types.

\- Technician assignment.

\- Priority and status management.

\- Administrator dashboard.

\- Technician dashboard.

\- Maintenance history.



\### Sprint 3 - Quality Assurance and Delivery



\- Unit testing.

\- Integration testing.

\- Accessibility improvements.

\- User acceptance testing.

\- Bug fixes.

\- Docker configuration.

\- Final documentation.



\### Story Point Distribution



| Sprint | Story Points |

|---|---|

| Sprint 1 | 16 |

| Sprint 2 | 16 |

| Sprint 3 | 16 |

| Total | 48 |



GitHub Projects was used to manage the development

backlog and track task progression.



\## Known Limitations



The application is a functional academic project

rather than a production-ready enterprise system.



Current limitations include:



\- SQLite is primarily suitable for smaller deployments.

\- Email confirmation is not enforced.

\- Technician registration is publicly available.

\- Production administrator provisioning is not implemented.

\- Maintenance history is not an immutable audit log.

\- Concurrent update protection does not cover every field

&#x20; or all stale form submissions.

\- Large datasets are not optimized through pagination.

\- Docker deployment is intended for local use.

\- Formal accessibility certification has not been conducted.

\- Historical database files remain in earlier Git commits

&#x20; and their contents have not been fully reviewed.



\## Future Improvements



Potential future development includes:



\- Automated recurring preventive maintenance scheduling.

\- Email notifications and reminders.

\- Advanced maintenance analytics.

\- Equipment QR codes.

\- Exportable maintenance reports.

\- Comprehensive audit logging.

\- Multi-site management.

\- Production database migration.

\- Production deployment and monitoring.

\- Additional automated test coverage.



\## References



\- Microsoft .NET Documentation

&#x20; https://learn.microsoft.com/dotnet/



\- ASP.NET Core Documentation

&#x20; https://learn.microsoft.com/aspnet/core/



\- Entity Framework Core Documentation

&#x20; https://learn.microsoft.com/ef/core/



\- SQLite Documentation

&#x20; https://www.sqlite.org/docs.html



\- Docker Documentation

&#x20; https://docs.docker.com/



\- GitHub Actions Documentation

&#x20; https://docs.github.com/actions



\- xUnit Documentation

&#x20; https://xunit.net/



\- WCAG 2.2

&#x20; https://www.w3.org/TR/WCAG22/



\## Author



Adam Jennani



System Development .NET



Medieinstitutet, 2026



\## Acknowledgements



This application was developed as a final degree project

to demonstrate practical knowledge of full-stack .NET

development, software architecture, database management,

security, automated testing, accessibility and agile

software development.

