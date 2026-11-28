using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SQMS.Models;

namespace SQMS.Data;

/// <summary>
/// Creates the schema (if needed) and seeds the administrator plus demo data.
/// Passwords come from configuration (appsettings.json: Seed section), never from source code.
/// </summary>
public static class DbSeeder
{
    public static async Task InitialiseAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();
        var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();

        // Creates SqmsDB from the model. If you prefer migrations, run
        //   dotnet ef migrations add InitialCreate
        // and replace this line with db.Database.Migrate();
        await db.Database.EnsureCreatedAsync();

        if (await db.Users.AnyAsync())
        {
            return;
        }

        var adminPassword = config["Seed:AdminPassword"] ?? throw new InvalidOperationException("Seed:AdminPassword is missing in appsettings.json.");
        var demoPassword = config["Seed:DemoPassword"] ?? adminPassword;
        var adminEmail = (config["Seed:AdminEmail"] ?? "admin@university.edu.pk").ToLowerInvariant();

        // ----- Departments -----
        var admissions = new Department { Name = "Admissions", Code = "ADM", Description = "Admission, enrolment and document verification." };
        var finance = new Department { Name = "Finance & Fees", Code = "FIN", Description = "Fee challans, scholarships and refunds." };
        var exams = new Department { Name = "Examinations", Code = "EXM", Description = "Results, grading, timetables and datesheets." };
        var hostel = new Department { Name = "Hostel Office", Code = "HST", Description = "Hostel allotment and maintenance." };
        var it = new Department { Name = "IT Services", Code = "ITS", Description = "Portal, email and network access." };
        db.Departments.AddRange(admissions, finance, exams, hostel, it);

        // ----- Categories (each routes to a default department) -----
        var feeCat = new QueryCategory { Name = "Fee Challan & Billing", DefaultDepartment = finance };
        var resultCat = new QueryCategory { Name = "Exam Results & Grading", DefaultDepartment = exams };
        var timetableCat = new QueryCategory { Name = "Timetable & Course Clash", DefaultDepartment = exams };
        var hostelCat = new QueryCategory { Name = "Hostel Accommodation", DefaultDepartment = hostel };
        var portalCat = new QueryCategory { Name = "Portal & Email Access", DefaultDepartment = it };
        var docCat = new QueryCategory { Name = "Document Verification", DefaultDepartment = admissions };
        db.QueryCategories.AddRange(feeCat, resultCat, timetableCat, hostelCat, portalCat, docCat);

        // ----- Users -----
        User NewUser(string name, string email, UserRole role, string password, string? regNo = null, Department? dept = null)
        {
            var user = new User { FullName = name, Email = email.ToLowerInvariant(), Role = role, RegistrationNo = regNo, Department = dept, IsActive = true };
            user.PasswordHash = hasher.HashPassword(user, password);
            return user;
        }

        var admin = NewUser("Dr. Tariq Mehmood", adminEmail, UserRole.Admin, adminPassword);
        var kamran = NewUser("Kamran Siddiqui", "kamran.siddiqui@university.edu.pk", UserRole.Staff, demoPassword, dept: finance);
        var sana = NewUser("Sana Rauf", "sana.rauf@university.edu.pk", UserRole.Staff, demoPassword, dept: exams);
        var imran = NewUser("Imran Qureshi", "imran.qureshi@university.edu.pk", UserRole.Staff, demoPassword, dept: hostel);
        var ayesha = NewUser("Ayesha Tariq", "ayesha.tariq@university.edu.pk", UserRole.Student, demoPassword, "2023-CS-114");
        var bilal = NewUser("Bilal Ahmed Khan", "bilal.khan@university.edu.pk", UserRole.Student, demoPassword, "2024-EE-042");
        var zainab = NewUser("Zainab Fatima", "zainab.fatima@university.edu.pk", UserRole.Student, demoPassword, "2022-BBA-089");
        db.Users.AddRange(admin, kamran, sana, imran, ayesha, bilal, zainab);

        await db.SaveChangesAsync();

        // ----- Queries with conversations -----
        var now = DateTime.UtcNow;

        var q1 = new StudentQuery
        {
            Title = "Fee challan not generated for Fall 2026",
            Description = "My Fall 2026 semester fee challan is still not appearing on the student portal even though course registration was finalized yesterday.",
            Status = QueryStatus.InProgress, Priority = QueryPriority.High,
            Student = ayesha, Category = feeCat, Department = finance, AssignedStaff = kamran,
            CreatedOn = now.AddHours(-2), UpdatedOn = now.AddHours(-1)
        };
        q1.Responses.Add(new QueryResponse { Responder = kamran, CreatedOn = now.AddMinutes(-70), Message = "We have verified your registration batch (CS-2023). The challan generation job is queued and your challan will be visible by 17:00 today." });
        q1.Responses.Add(new QueryResponse { Responder = kamran, IsInternalNote = true, CreatedOn = now.AddMinutes(-65), Message = "Batch job #CS-2023 failed twice on the nightly run. Asked IT Services to re-run it; do not promise a time to the student again." });

        var q2 = new StudentQuery
        {
            Title = "Mid-term result discrepancy in CS-301",
            Description = "My CS-301 Operating Systems mid-term score shows 14/30 on the portal, whereas my marked paper returned in class shows 24/30.",
            Status = QueryStatus.Assigned, Priority = QueryPriority.High,
            Student = ayesha, Category = resultCat, Department = exams,
            CreatedOn = now.AddDays(-1), UpdatedOn = now.AddDays(-1)
        };

        var q3 = new StudentQuery
        {
            Title = "Timetable clash between CS-305 and MT-210",
            Description = "Both CS-305 (Section B) and MT-210 (Section A) are scheduled on Tuesday 11:00-12:30. Requesting section transfer for MT-210.",
            Status = QueryStatus.Submitted, Priority = QueryPriority.Medium,
            Student = ayesha, Category = timetableCat, Department = exams,
            CreatedOn = now.AddDays(-2), UpdatedOn = now.AddDays(-2)
        };

        var q4 = new StudentQuery
        {
            Title = "Hostel room change request",
            Description = "Requesting a change from Block C to Block A because of a long-term water seepage problem in my current room.",
            Status = QueryStatus.Resolved, Priority = QueryPriority.Low,
            Student = ayesha, Category = hostelCat, Department = hostel, AssignedStaff = imran,
            CreatedOn = now.AddDays(-9), UpdatedOn = now.AddDays(-6)
        };
        q4.Responses.Add(new QueryResponse { Responder = imran, CreatedOn = now.AddDays(-6), Message = "Room A-214 is available. Please collect the allotment slip from the Hostel Office within three working days." });

        var q5 = new StudentQuery
        {
            Title = "Merit scholarship fee waiver not reflected in installment #2",
            Description = "My merit scholarship was approved in September but installment #2 still shows the full fee amount.",
            Status = QueryStatus.Assigned, Priority = QueryPriority.High,
            Student = bilal, Category = feeCat, Department = finance,
            CreatedOn = now.AddHours(-5), UpdatedOn = now.AddHours(-5)
        };

        var q6 = new StudentQuery
        {
            Title = "Duplicate semester library fine posted on student ledger",
            Description = "The library fine of PKR 1,500 appears twice on my ledger for the Spring 2026 semester.",
            Status = QueryStatus.Submitted, Priority = QueryPriority.Medium,
            Student = zainab, Category = feeCat, Department = finance,
            CreatedOn = now.AddDays(-1).AddHours(-3), UpdatedOn = now.AddDays(-1).AddHours(-3)
        };

        db.Queries.AddRange(q1, q2, q3, q4, q5, q6);
        await db.SaveChangesAsync();
    }
}
