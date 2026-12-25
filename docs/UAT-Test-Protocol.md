\# User Acceptance Testing Protocol



\## 1. Project Information



\*\*Project:\*\* Industrial Maintenance Management System (IMMS)  

\*\*Developer:\*\* Adam Jennani  

\*\*Education:\*\* System Development .NET  

\*\*Institution:\*\* Medieinstitutet  

\*\*Sprint:\*\* Sprint 3  

\*\*Testing Type:\*\* User Acceptance Testing  

\*\*Test Environment:\*\* Local Development Environment  

\*\*Tester:\*\* Adam Jennani  



\## 2. Purpose



The purpose of User Acceptance Testing (UAT) is to verify that the Industrial Maintenance Management System meets its intended functional requirements and supports realistic industrial maintenance workflows.



The testing focuses on usability, functionality, authorization, data integrity and operational reliability from the perspective of administrators and maintenance technicians.



\## 3. Test Objectives



\- Verify authentication and role-based authorization.

\- Validate industrial equipment management.

\- Verify preventive and corrective maintenance workflows.

\- Validate technician assignment and work order prioritization.

\- Verify work order lifecycle management.

\- Validate maintenance history and dashboard functionality.

\- Verify data persistence and unauthorized access prevention.



\## 4. Test Environment



\- Application Framework: ASP.NET Core MVC

\- Runtime: .NET 10

\- Database: SQLite

\- ORM: Entity Framework Core

\- Authentication: ASP.NET Core Identity

\- Operating System: Windows

\- Browser: Mozilla Firefox

\- Testing Method: Manual, developer-led acceptance testing



\## 5. User Roles



\### Administrator



Responsible for managing industrial equipment, creating work orders, assigning technicians, monitoring maintenance activities and reviewing maintenance history.



\### Technician



Responsible for reviewing assigned work orders, performing maintenance activities, updating work order statuses and documenting completed maintenance.



\## 6. Acceptance Test Cases



| Test ID | Test Scenario | Expected Result | Actual Result | Status |

|---|---|---|---|---|

|| UAT-01 | User registration | New user receives the Technician role | User registered successfully and received the Technician role | Passed |

| UAT-02 | Login and logout | Authentication and logout function correctly | Valid login, invalid login and logout behaved as expected | Passed |

| UAT-03 | Role-based access | Users receive appropriate role permissions | Role permissions and restricted routes behaved as expected | Passed |Tested |



| UAT-04 | Create industrial equipment | Equipment is successfully created and stored | Pending | Not Tested |

| UAT-05 | Edit industrial equipment | Equipment information is successfully updated | Pending | Not Tested |

| UAT-06 | Search and filter assets | Relevant equipment records are displayed | Pending | Not Tested |

| UAT-07 | Create preventive work order | Preventive work order is successfully created | Pending | Not Tested |

| UAT-08 | Create corrective work order | Corrective work order is successfully created | Pending | Not Tested |

| UAT-09 | Assign and reassign technician | Work order assignment is updated correctly | Pending | Not Tested |

| UAT-10 | Update work order priority | Priority is successfully updated | Pending | Not Tested |

| UAT-11 | View assigned work orders | Technician sees only assigned work orders | Pending | Not Tested |

| UAT-12 | Start maintenance task | Work order changes from Open to In Progress | Pending | Not Tested |

| UAT-13 | Complete maintenance task | Work order is completed and timestamped | Pending | Not Tested |

| UAT-14 | Validate completion notes | Completion without valid notes is prevented | Pending | Not Tested |

| UAT-15 | Cancel work order | Administrator successfully cancels an active work order | Pending | Not Tested |

| UAT-16 | View maintenance history | Completed maintenance records are displayed according to user permissions | Pending | Not Tested |

| UAT-17 | Administrator Dashboard | System-wide maintenance statistics are displayed correctly | Pending | Not Tested |

| UAT-18 | Technician Dashboard | Personalized maintenance statistics are displayed correctly | Pending | Not Tested |

| UAT-19 | Unauthorized access prevention | Restricted resources cannot be accessed by unauthorized users | Pending | Not Tested |

| UAT-20 | Data persistence | Application data remains available after restart | Pending | Not Tested |



\## 7. Defect Register



| Defect ID | Related Test | Description | Severity | Status |

|---|---|---|---|---|

| — | — | No defects recorded yet | — | — |



\## 8. Acceptance Criteria



The application is considered ready for project delivery when:



\- All critical functional requirements have been verified.

\- No unresolved critical or high-severity defects remain.

\- Authentication and authorization function correctly.

\- Industrial maintenance workflows operate as intended.

\- Application data is stored and retrieved correctly.

\- Identified limitations and unresolved issues are documented.



\## 9. Test Results Summary



| Metric | Result |

|---|---|

| Total Test Cases | 20 |

| Executed | 0 |

| Passed | 0 |

| Failed | 0 |

| Not Tested | 20 |

| Pass Rate | N/A |



\## 10. Final Evaluation



Pending completion of acceptance testing.



\## 11. Testing Limitations



Testing is performed in a local development environment by the project developer. The results represent developer-led acceptance testing rather than independent validation by industrial end users.

