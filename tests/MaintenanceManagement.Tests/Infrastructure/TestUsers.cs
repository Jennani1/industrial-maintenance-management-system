using MaintenanceManagement.Web.Models;

namespace MaintenanceManagement.Tests.Infrastructure;

public static class TestUsers
{
    public const string AdministratorEmail =
        "admin@imms-test.local";

    public const string TechnicianOneId =
        "test-technician-001";

    public const string TechnicianOneEmail =
        "technician1@imms-test.local";

    public const string TechnicianTwoId =
        "test-technician-002";

    public const string TechnicianTwoEmail =
        "technician2@imms-test.local";

    public const string AdministratorRole =
        AppRoles.Administrator;

    public const string TechnicianRole =
        AppRoles.Technician;
}