using System.Security.Claims;
using CareerPath.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CareerPath.Models;

internal static class PageHelpers
{
    public static int GetUserId(PageModel model)
    {
        var value = model.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return value is null || !int.TryParse(value, out var id) ? 0 : id;
    }
}

internal static class AuthHelper
{
    public static Task SignInAsync(HttpContext context, dynamic user)
    {
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.Name, (string)user.name),
            new Claim(ClaimTypes.Role, (string)user.role),
            new Claim(ClaimTypes.NameIdentifier, ((int)user.userid).ToString())
        };
        var identity = new ClaimsIdentity(claims, "Cookie");
        return context.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));
    }
}

public class LoginModel : PageModel
{
    private readonly CareerPathDb _db;

    public string? Error { get; set; }

    public LoginModel(CareerPathDb db)
    {
        _db = db;
    }

    public async Task<IActionResult> OnGet()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            string? role = User.FindFirst(ClaimTypes.Role)?.Value;
            return role switch
            {
                "Student" => RedirectToPage("/Student/Dashboard"),
                "CompanyRep" => RedirectToPage("/Recruiter/Dashboard"),
                _ => RedirectToPage("/Admin/Overview")
            };
        }
        return Page();
    }

    public async Task<IActionResult> OnPost(string email, string password)
    {
        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
        {
            Error = "Please enter both email and password.";
            return Page();
        }

        var user = _db.GetUserByEmailAndPassword(email, password);
        if (user == null)
        {
            Error = "Invalid email or password, or the account is not active.";
            return Page();
        }
        if ((string)user.accountstatus != "Active")
        {
            Error = "The account is not active.";
            return Page();
        }

        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.Name, (string)user.name),
            new Claim(ClaimTypes.Role, (string)user.role),
            new Claim(ClaimTypes.NameIdentifier, ((int)user.userid).ToString())
        };
        var identity = new ClaimsIdentity(claims, "Cookie");
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));

        string? role = (string)user.role;
        return role switch
        {
            "Student" => RedirectToPage("/Student/Dashboard"),
            "CompanyRep" => RedirectToPage("/Recruiter/Dashboard"),
            _ => RedirectToPage("/Admin/Overview")
        };
    }
}

[Authorize(Roles = "Student")]
public class StudentDashboardModel : PageModel
{
    private readonly CareerPathDb _db;

    public int UserId { get; private set; }
    public dynamic Student = null!;
    public List<dynamic> Skills = new();
    public List<dynamic> Courses = new();
    public List<dynamic> Projects = new();

    public StudentDashboardModel(CareerPathDb db)
    {
        _db = db;
    }

    public void OnGet()
    {
        UserId = PageHelpers.GetUserId(this);
        var students = _db.GetStudentByUserId(UserId);
        if (students.Count > 0)
        {
            Student = students[0];
            int sid = (int)Student.studentid;
            Skills = _db.GetStudentSkills(sid);
            Courses = _db.GetStudentCourses(sid);
            Projects = _db.GetStudentProjects(sid);
        }
    }
}

[Authorize(Roles = "Student")]
public class StudentMyApplicationsModel : PageModel
{
    private readonly CareerPathDb _db;

    public int UserId { get; private set; }
    public List<dynamic> Applications = new();
    public List<dynamic> Statuses = new();

    public StudentMyApplicationsModel(CareerPathDb db)
    {
        _db = db;
    }

    public void OnGet()
    {
        UserId = PageHelpers.GetUserId(this);
        Applications = _db.GetApplicationsForStudent(UserId);
        Statuses = _db.GetApplicationStatuses();
    }
}

[Authorize(Roles = "CompanyRep")]
public class RecruiterDashboardModel : PageModel
{
    private readonly CareerPathDb _db;

    public int UserId { get; private set; }
    public List<dynamic> Internships = new();

    public RecruiterDashboardModel(CareerPathDb db)
    {
        _db = db;
    }

    public void OnGet()
    {
        UserId = PageHelpers.GetUserId(this);
        int? companyId = _db.GetCompanyIdForUser(UserId);
        if (companyId.HasValue)
        {
            Internships = _db.GetInternshipsForCompany(companyId.Value);
        }
    }
}

[Authorize(Roles = "CompanyRep")]
public class RecruiterPostingApplicantsModel : PageModel
{
    private readonly CareerPathDb _db;

    public int? InternshipId { get; private set; }
    public List<dynamic> Applications = new();

    public RecruiterPostingApplicantsModel(CareerPathDb db)
    {
        _db = db;
    }

    public void OnGet()
    {
        InternshipId = int.TryParse(Request.Query["internshipId"].ToString(), out var id) ? id : null;
        if (InternshipId.HasValue)
        {
            Applications = _db.GetApplicationsForInternship(InternshipId.Value);
        }
    }
}

[Authorize(Roles = "Admin")]
public class AdminOverviewModel : PageModel
{
    private readonly CareerPathDb _db;

    public List<dynamic> UserRoleCounts = new();
    public List<dynamic> AccountStatusCounts = new();
    public List<dynamic> CompanyApprovalCounts = new();

    public AdminOverviewModel(CareerPathDb db)
    {
        _db = db;
    }

    public void OnGet()
    {
        UserRoleCounts = _db.GetUserRoleCounts();
        AccountStatusCounts = _db.GetAccountStatusCounts();
        CompanyApprovalCounts = _db.GetCompanyApprovalCounts();
    }
}

[Authorize(Roles = "Admin")]
public class AdminAccountsModel : PageModel
{
    private readonly CareerPathDb _db;

    public List<dynamic> Users = new();

    public AdminAccountsModel(CareerPathDb db)
    {
        _db = db;
    }

    public void OnGet()
    {
        Users = _db.GetUsers();
    }
}

[Authorize(Roles = "Admin")]
public class AdminCompanyApprovalsModel : PageModel
{
    private readonly CareerPathDb _db;

    public List<dynamic> Companies = new();

    public AdminCompanyApprovalsModel(CareerPathDb db)
    {
        _db = db;
    }

    public void OnGet()
    {
        Companies = _db.GetCompanies();
    }
}

[Authorize(Roles = "Admin")]
public class AdminReportsModel : PageModel
{
    private readonly CareerPathDb _db;

    public List<dynamic> ApplicantsPerInternship = new();
    public List<dynamic> MostRequiredSkills = new();

    public AdminReportsModel(CareerPathDb db)
    {
        _db = db;
    }

    public void OnGet()
    {
        ApplicantsPerInternship = _db.GetApplicantsPerInternship();
        MostRequiredSkills = _db.GetMostRequiredSkills();
    }
}

// ---------- Logout ----------

public class LogoutModel : PageModel
{
    public async Task<IActionResult> OnGet()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToPage("/Index");
    }
}

// ---------- Register ----------

public class RegisterModel : PageModel
{
}

public class StudentRegisterModel : PageModel
{
    private readonly CareerPathDb _db;

    public string? Error { get; set; }

    public StudentRegisterModel(CareerPathDb db)
    {
        _db = db;
    }

    public async Task<IActionResult> OnPost(string Name, string Email, string Password, string ConfirmPassword, string Major, string Gpa, string StudyYear, string University)
    {
        if (string.IsNullOrWhiteSpace(Name) || string.IsNullOrWhiteSpace(Email) || string.IsNullOrWhiteSpace(Password)
            || string.IsNullOrWhiteSpace(ConfirmPassword) || string.IsNullOrWhiteSpace(Major) || string.IsNullOrWhiteSpace(University))
        {
            Error = "Please fill in all required fields.";
            return Page();
        }
        if (Password != ConfirmPassword)
        {
            Error = "Passwords do not match.";
            return Page();
        }
        decimal gpa;
        if (!decimal.TryParse(Gpa, out gpa) || gpa < 0m || gpa > 4m)
        {
            Error = "GPA must be a number between 0 and 4.";
            return Page();
        }
        int studyYear;
        if (!int.TryParse(StudyYear, out studyYear) || studyYear < 1 || studyYear > 5)
        {
            Error = "Study year must be between 1 and 5.";
            return Page();
        }

        int userId = _db.InsertUser(Name!, Email!, Password!, "Student", "Active");
        _db.InsertStudent(userId, Major!, gpa, studyYear, University!);

        var user = _db.GetUserById(userId);
        await AuthHelper.SignInAsync(HttpContext, user!);
        return RedirectToPage("/Student/Dashboard");
    }
}

public class CompanyRepRegisterModel : PageModel
{
    private readonly CareerPathDb _db;

    public string? Error { get; set; }

    public CompanyRepRegisterModel(CareerPathDb db)
    {
        _db = db;
    }

    public async Task<IActionResult> OnPost(string Name, string Email, string Password, string ConfirmPassword, string CompanyName, string Industry, string Website)
    {
        if (string.IsNullOrWhiteSpace(Name) || string.IsNullOrWhiteSpace(Email) || string.IsNullOrWhiteSpace(Password)
            || string.IsNullOrWhiteSpace(ConfirmPassword) || string.IsNullOrWhiteSpace(CompanyName) || string.IsNullOrWhiteSpace(Industry))
        {
            Error = "Please fill in all required fields.";
            return Page();
        }
        if (Password != ConfirmPassword)
        {
            Error = "Passwords do not match.";
            return Page();
        }

        int userId = _db.InsertUser(Name!, Email!, Password!, "CompanyRep", "Active");
        string? website = string.IsNullOrWhiteSpace(Website) ? null : Website;
        int companyId = _db.InsertCompany(CompanyName!, Industry!, "Pending", website);
        _db.InsertCompanyRepresentative(companyId, userId);

        var user = _db.GetUserById(userId);
        await AuthHelper.SignInAsync(HttpContext, user!);
        return RedirectToPage("/Recruiter/Dashboard");
    }
}

public class StudentNotificationsModel : PageModel
{
    private readonly CareerPathDb _db;

    public int UserId { get; private set; }
    public List<dynamic> Notifications = new();

    public StudentNotificationsModel(CareerPathDb db) { _db = db; }

    public void OnGet()
    {
        UserId = PageHelpers.GetUserId(this);
        Notifications = _db.GetNotifications(UserId);
    }
}

// ---------- Recruiter ----------

[Authorize(Roles = "CompanyRep")]
public class RecruiterMyPostingsModel : PageModel
{
    private readonly CareerPathDb _db;

    public List<dynamic> Internships = new();

    public RecruiterMyPostingsModel(CareerPathDb db) { _db = db; }

    public void OnGet()
    {
        int? companyId = _db.GetCompanyIdForUser(PageHelpers.GetUserId(this));
        if (companyId.HasValue)
        {
            Internships = _db.GetInternshipsForCompany(companyId.Value);
        }
    }
}

[Authorize(Roles = "CompanyRep")]
public class RecruiterCompanyProfileModel : PageModel
{
    private readonly CareerPathDb _db;

    public dynamic Company = null!;
    public List<dynamic> Reps = new();

    public RecruiterCompanyProfileModel(CareerPathDb db)
    {
        _db = db;
    }

    public void OnGet()
    {
        int userId = PageHelpers.GetUserId(this);
        int? companyId = _db.GetCompanyIdForUser(userId);
        if (companyId.HasValue)
        {
            var all = _db.GetCompanies();
            var match = all.FirstOrDefault(c => (int)c.companyid == companyId.Value);
            if (match != null)
            {
                Company = match;
            }
            Reps = _db.GetCompanyReps().Where(r => (int)r.companyid == companyId.Value).ToList();
        }
    }
}

// ---------- Admin extras ----------

[Authorize(Roles = "Admin")]
public class AdminAnnouncementsModel : PageModel
{
    private readonly CareerPathDb _db;

    public List<dynamic> Notifications = new();

    public AdminAnnouncementsModel(CareerPathDb db) { _db = db; }

    public void OnGet()
    {
        Notifications = _db.GetAllNotifications();
    }
}

[Authorize(Roles = "Admin")]
public class AdminSkillsModel : PageModel
{
    private readonly CareerPathDb _db;

    public List<dynamic> Skills = new();

    public AdminSkillsModel(CareerPathDb db)
    {
        _db = db;
    }

    public void OnGet()
    {
        Skills = _db.GetSkills();
    }
}

[Authorize(Roles = "Admin")]
public class AdminCoursesModel : PageModel
{
    private readonly CareerPathDb _db;

    public List<dynamic> Courses = new();

    public AdminCoursesModel(CareerPathDb db)
    {
        _db = db;
    }

    public void OnGet()
    {
        Courses = _db.GetCourses();
    }
}

[Authorize(Roles = "Admin")]
public class AdminPostingsModel : PageModel
{
    private readonly CareerPathDb _db;

    public List<dynamic> Internships = new();

    public AdminPostingsModel(CareerPathDb db)
    {
        _db = db;
    }

    public void OnGet()
    {
        Internships = _db.GetInternships();
    }
}

// ---------- Change password ----------

[Authorize]
public class ChangePasswordModel : PageModel
{
    private readonly CareerPathDb _db;

    public int UserId { get; private set; }
    public string? CurrentPassword { get; set; }
    public string? NewPassword { get; set; }
    public string? ConfirmPassword { get; set; }
    public string? Error { get; set; }

    public ChangePasswordModel(CareerPathDb db)
    {
        _db = db;
    }

    public void OnGet()
    {
        UserId = PageHelpers.GetUserId(this);
    }

    public async Task<IActionResult> OnPost(string CurrentPassword, string NewPassword, string ConfirmPassword)
    {
        if (string.IsNullOrWhiteSpace(CurrentPassword) || string.IsNullOrWhiteSpace(NewPassword) || string.IsNullOrWhiteSpace(ConfirmPassword))
        {
            Error = "Please fill in all fields.";
            return Page();
        }
        if (NewPassword != ConfirmPassword)
        {
            Error = "New passwords do not match.";
            return Page();
        }
        var user = _db.GetUserById(UserId);
        if (user == null)
        {
            Error = "User not found.";
            return Page();
        }
        if ((string)user.password != CurrentPassword)
        {
            Error = "Current password is incorrect.";
            return Page();
        }
        _db.UpdatePassword(UserId, NewPassword);
        return RedirectToPage("/Index");
    }
}

public class InternshipsDirectoryModel : PageModel
{
    private readonly CareerPathDb _db;

    public string? Field { get; set; }
    public string? Location { get; set; }
    public string? Duration { get; set; }
    public List<dynamic> Internships = new();

    public InternshipsDirectoryModel(CareerPathDb db)
    {
        _db = db;
    }

    public void OnGet()
    {
        Field = Request.Query["field"].ToString();
        Location = Request.Query["location"].ToString();
        Duration = Request.Query["duration"].ToString();
        Internships = _db.GetInternshipsFiltered(Field, Location, Duration);
    }
}
