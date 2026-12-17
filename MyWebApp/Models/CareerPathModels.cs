using System.Security.Claims;
using System.Security.Cryptography;
using CareerPath.Data;
using CareerPath.Services;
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
    // PBKDF2 password hashing. Format: pbkdf2$<iterations>$<salt b64>$<hash b64>
    // Legacy plaintext passwords (seed data) still verify and are upgraded on login.
    public static string HashPassword(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, 100_000, HashAlgorithmName.SHA256, 32);
        return $"pbkdf2$100000${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }

    public static bool IsHashed(string stored) => stored.StartsWith("pbkdf2$", StringComparison.Ordinal);

    public static bool VerifyPassword(string password, string stored)
    {
        if (!IsHashed(stored))
        {
            return string.Equals(password, stored, StringComparison.Ordinal);
        }
        var parts = stored.Split('$');
        if (parts.Length != 4 || !int.TryParse(parts[1], out var iterations)) return false;
        var salt = Convert.FromBase64String(parts[2]);
        var expected = Convert.FromBase64String(parts[3]);
        var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, expected.Length);
        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }

    public static bool IsValidEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email)) return false;
        var e = email.Trim();
        var at = e.IndexOf('@');
        return at > 0 && at == e.LastIndexOf('@') && at < e.Length - 1
            && e.IndexOf('.', at) > at + 1 && e.IndexOf('.', at) < e.Length - 1
            && !e.Any(char.IsWhiteSpace);
    }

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
    public bool AccountSuspended { get; set; }
    public bool AccountPending { get; set; }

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

        var user = _db.GetUserByEmail(email);
        if (user == null || !AuthHelper.VerifyPassword(password, (string)user.password))
        {
            Error = "Invalid email or password.";
            return Page();
        }
        if ((string)user.accountstatus != "Active")
        {
            AccountSuspended = (string)user.accountstatus == "Suspended";
            AccountPending = (string)user.accountstatus == "Pending";
            Error = AccountSuspended
                ? "Your account has been suspended. Please contact an administrator."
                : "Your account is pending approval.";
            return Page();
        }
        if (!AuthHelper.IsHashed((string)user.password))
        {
            _db.UpdatePassword((int)user.userid, AuthHelper.HashPassword(password));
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
    public dynamic User = null!;
    public List<dynamic> Skills = new();
    public List<dynamic> Courses = new();
    public List<dynamic> Projects = new();
    public List<dynamic> Goals = new();
    public List<dynamic> Applications = new();
    public List<dynamic> Internships = new();

    public StudentDashboardModel(CareerPathDb db)
    {
        _db = db;
    }

    public void OnGet()
    {
        UserId = PageHelpers.GetUserId(this);
        User = _db.GetUserById(UserId);
        var students = _db.GetStudentByUserId(UserId);
        if (students.Count > 0)
        {
            Student = students[0];
            int sid = (int)Student.studentid;
            Skills = _db.GetStudentSkills(sid);
            Courses = _db.GetStudentCourses(sid);
            Projects = _db.GetStudentProjects(sid);
            Goals = _db.GetStudentGoals(sid);
            Applications = _db.GetApplicationsForStudent(sid);
        }
        Internships = _db.GetInternshipsFiltered(null, null, null)
            .Where(i => (string)i.status == "Open").Take(6).ToList();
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
        var students = _db.GetStudentByUserId(UserId);
        int sid = students.Count > 0 ? (int)students[0].studentid : 0;
        Applications = _db.GetApplicationsForStudent(sid);
        Statuses = _db.GetApplicationStatuses();
    }

    public IActionResult OnPostWithdraw(int applicationId)
    {
        var application = _db.GetApplicationById(applicationId);
        if (application == null) return RedirectToPage("/Student/MyApplications");
        var students = _db.GetStudentByUserId(PageHelpers.GetUserId(this));
        if (students.Count == 0 || (int)application.studentid != (int)students[0].studentid)
        {
            return RedirectToPage("/Student/MyApplications");
        }
        if ((string)application.current_status != "pending" && (string)application.current_status != "Under Review")
        {
            return RedirectToPage("/Student/MyApplications");
        }
        _db.UpdateApplicationStatus(applicationId, "Withdrawn");
        return RedirectToPage("/Student/MyApplications");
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
    public dynamic Internship = null!;
    public string? SearchTerm { get; set; }
    public List<dynamic> Applications = new();

    public RecruiterPostingApplicantsModel(CareerPathDb db)
    {
        _db = db;
    }

    public void OnGet()
    {
        InternshipId = int.TryParse(Request.Query["internshipId"].ToString(), out var id) ? id : null;
        SearchTerm = Request.Query["search"].ToString();
        if (InternshipId.HasValue)
        {
            Internship = _db.GetInternshipById(InternshipId.Value);
            Applications = _db.GetApplicationsForInternship(InternshipId.Value, SearchTerm);
        }
    }

    public IActionResult OnPostUpdateStatus(int applicationId, string status)
    {
        var application = _db.GetApplicationById(applicationId);
        if (application == null) return RedirectToPage("/Recruiter/Dashboard");
        int? companyId = _db.GetCompanyIdForUser(PageHelpers.GetUserId(this));
        if (!companyId.HasValue || (int)application.companyid != companyId.Value)
        {
            return RedirectToPage("/Recruiter/Dashboard");
        }
        var allowed = new[] { "pending", "Under Review", "Accepted", "Rejected", "Withdrawn" };
        if (!allowed.Contains(status)) status = "Under Review";
        int historyId = _db.UpdateApplicationStatus(applicationId, status);
        _db.InsertNotification((int)application.student_userid,
            $"Your application for '{application.position_title}' is now: {status}.", historyId);
        return RedirectToPage("/Recruiter/PostingApplicants", new { internshipId = (int)application.internshipid });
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
    public string? SearchTerm { get; set; }

    public AdminAccountsModel(CareerPathDb db)
    {
        _db = db;
    }

    public void OnGet()
    {
        SearchTerm = Request.Query["search"].ToString();
        Users = _db.GetUsers(SearchTerm);
    }

    public IActionResult OnPostSetAccountStatus(int userId, string status)
    {
        if (status == "Active" || status == "Suspended" || status == "Pending")
        {
            _db.UpdateAccountStatus(userId, status);
        }
        return RedirectToPage("/Admin/Accounts");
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

    public IActionResult OnPostSetApproval(int companyId, string status)
    {
        if (status == "Approved" || status == "Rejected" || status == "Pending")
        {
            _db.UpdateCompanyApproval(companyId, status);
            if (status == "Approved") _db.SetCompanyRepAccountStatus(companyId, "Active");
        }
        return RedirectToPage("/Admin/CompanyApprovals");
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
        if (!AuthHelper.IsValidEmail(Email))
        {
            Error = "Please enter a valid email address.";
            return Page();
        }
        if (Password!.Length < 6)
        {
            Error = "Password must be at least 6 characters.";
            return Page();
        }
        if (_db.GetUserByEmail(Email!.Trim()) != null)
        {
            Error = "An account with this email already exists.";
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

        int userId = _db.InsertUser(Name!, Email!, AuthHelper.HashPassword(Password!), "Student", "Active");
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

    public IActionResult OnPost(string Name, string Email, string Password, string ConfirmPassword, string CompanyName, string Industry, string Website)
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
        if (!AuthHelper.IsValidEmail(Email))
        {
            Error = "Please enter a valid email address.";
            return Page();
        }
        if (Password!.Length < 6)
        {
            Error = "Password must be at least 6 characters.";
            return Page();
        }
        if (_db.GetUserByEmail(Email!.Trim()) != null)
        {
            Error = "An account with this email already exists.";
            return Page();
        }

        int userId = _db.InsertUser(Name!, Email!, AuthHelper.HashPassword(Password!), "CompanyRep", "Pending");
        string? website = string.IsNullOrWhiteSpace(Website) ? null : Website;
        int companyId = _db.InsertCompany(CompanyName!, Industry!, "Pending", website);
        _db.InsertCompanyRepresentative(companyId, userId);

        return RedirectToPage("/PendingApproval");
    }
}

[Authorize(Roles = "Student")]
public class StudentNotificationsModel : PageModel
{
    private readonly CareerPathDb _db;
    private readonly AnnouncementService _announcements;

    public int UserId { get; private set; }
    public List<dynamic> Notifications = new();
    public List<Announcement> Announcements = new();

    public StudentNotificationsModel(CareerPathDb db, AnnouncementService announcements)
    {
        _db = db;
        _announcements = announcements;
    }

    public async Task OnGetAsync()
    {
        UserId = PageHelpers.GetUserId(this);
        Notifications = _db.GetNotifications(UserId);
        Announcements = await _announcements.GetForRoleAsync("Student");
    }
}

// ---------- Recruiter ----------

[Authorize(Roles = "CompanyRep")]
public class RecruiterMyPostingsModel : PageModel
{
    private readonly CareerPathDb _db;

    public List<dynamic> Internships = new();

    public RecruiterMyPostingsModel(CareerPathDb db) { _db = db; }

    public string? SearchTerm { get; set; }

    public void OnGet()
    {
        SearchTerm = Request.Query["search"].ToString();
        int? companyId = _db.GetCompanyIdForUser(PageHelpers.GetUserId(this));
        if (companyId.HasValue)
        {
            Internships = _db.GetInternshipsForCompany(companyId.Value, SearchTerm);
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

    public string? Error { get; set; }

    public IActionResult OnPostUpdate(string companyName, string industry, string? website)
    {
        int? companyId = _db.GetCompanyIdForUser(PageHelpers.GetUserId(this));
        if (!companyId.HasValue) return RedirectToPage("/Recruiter/Dashboard");
        if (string.IsNullOrWhiteSpace(companyName) || string.IsNullOrWhiteSpace(industry))
        {
            Error = "Company name and industry are required.";
            OnGet();
            return Page();
        }
        _db.UpdateCompanyProfile(companyId.Value, companyName.Trim(), industry.Trim(),
            string.IsNullOrWhiteSpace(website) ? null : website.Trim());
        return RedirectToPage("/Recruiter/CompanyProfile");
    }
}

// ---------- Admin extras ----------

[Authorize(Roles = "Admin")]
public class AdminAnnouncementsModel : PageModel
{
    private readonly CareerPathDb _db;
    private readonly AnnouncementService _announcements;

    public List<dynamic> Notifications = new();
    public List<Announcement> Announcements = new();
    public string? Error { get; set; }

    public AdminAnnouncementsModel(CareerPathDb db, AnnouncementService announcements)
    {
        _db = db;
        _announcements = announcements;
    }

    public async Task OnGetAsync()
    {
        Notifications = _db.GetAllNotifications();
        Announcements = await _announcements.GetAllAsync();
    }

    private bool Validate(string title, string message, string audience)
    {
        if (string.IsNullOrWhiteSpace(title) || title.Trim().Length > 150)
        {
            Error = "Title is required (max 150 characters).";
            return false;
        }
        if (string.IsNullOrWhiteSpace(message) || message.Trim().Length > 800)
        {
            Error = "Message is required (max 800 characters).";
            return false;
        }
        if (!AnnouncementService.Audiences.Contains(audience))
        {
            Error = "Invalid audience.";
            return false;
        }
        return true;
    }

    public async Task<IActionResult> OnPostPublish(string title, string message, string audience)
    {
        if (!Validate(title, message, audience))
        {
            await OnGetAsync();
            return Page();
        }
        await _announcements.CreateAsync(title, message, audience,
            PageHelpers.GetUserId(this), User.Identity?.Name ?? "Administrator");
        return RedirectToPage("/Admin/Announcements");
    }

    public async Task<IActionResult> OnPostEdit(string id, string title, string message, string audience)
    {
        if (!Validate(title, message, audience))
        {
            await OnGetAsync();
            return Page();
        }
        await _announcements.UpdateAsync(id, title, message, audience);
        return RedirectToPage("/Admin/Announcements");
    }

    public async Task<IActionResult> OnPostDelete(string id)
    {
        await _announcements.DeleteAsync(id);
        return RedirectToPage("/Admin/Announcements");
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

    public IActionResult OnPostAdd(string skillName, string skillType)
    {
        if (!string.IsNullOrWhiteSpace(skillName))
        {
            _db.InsertSkill(skillName.Trim(), string.IsNullOrWhiteSpace(skillType) ? "Technical" : skillType.Trim());
        }
        return RedirectToPage("/Admin/Skills");
    }

    public IActionResult OnPostDelete(int skillId)
    {
        _db.DeleteSkill(skillId);
        return RedirectToPage("/Admin/Skills");
    }

    public IActionResult OnPostEdit(int skillId, string skillName, string skillType)
    {
        if (skillId > 0 && !string.IsNullOrWhiteSpace(skillName))
        {
            _db.UpdateSkill(skillId, skillName.Trim(), string.IsNullOrWhiteSpace(skillType) ? "Technical" : skillType.Trim());
        }
        return RedirectToPage("/Admin/Skills");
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

    public IActionResult OnPostAdd(string courseName)
    {
        if (!string.IsNullOrWhiteSpace(courseName))
        {
            _db.InsertCourse(courseName.Trim());
        }
        return RedirectToPage("/Admin/Courses");
    }

    public IActionResult OnPostDelete(int courseId)
    {
        _db.DeleteCourse(courseId);
        return RedirectToPage("/Admin/Courses");
    }

    public IActionResult OnPostEdit(int courseId, string courseName)
    {
        if (courseId > 0 && !string.IsNullOrWhiteSpace(courseName))
        {
            _db.UpdateCourse(courseId, courseName.Trim());
        }
        return RedirectToPage("/Admin/Courses");
    }
}

[Authorize(Roles = "Admin")]
public class AdminPostingsModel : PageModel
{
    private readonly CareerPathDb _db;

    public List<dynamic> Internships = new();
    public string? SearchTerm { get; set; }

    public AdminPostingsModel(CareerPathDb db)
    {
        _db = db;
    }

    public void OnGet()
    {
        SearchTerm = Request.Query["search"].ToString();
        Internships = _db.GetInternships(SearchTerm);
    }

    public IActionResult OnPostSetStatus(int internshipId, string status)
    {
        if (status == "Open" || status == "Closed")
        {
            _db.SetInternshipStatus(internshipId, status);
        }
        return RedirectToPage("/Admin/Postings");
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
        UserId = PageHelpers.GetUserId(this);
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
        if (NewPassword.Length < 6)
        {
            Error = "Password must be at least 6 characters.";
            return Page();
        }
        var user = _db.GetUserById(UserId);
        if (user == null)
        {
            Error = "User not found.";
            return Page();
        }
        if (!AuthHelper.VerifyPassword(CurrentPassword, (string)user.password))
        {
            Error = "Current password is incorrect.";
            return Page();
        }
        _db.UpdatePassword(UserId, AuthHelper.HashPassword(NewPassword));
        return RedirectToPage("/Index");
    }
}

public class InternshipsDirectoryModel : PageModel
{
    private readonly CareerPathDb _db;

    public string? Field { get; set; }
    public string? Location { get; set; }
    public string? Duration { get; set; }
    public string? SearchTerm { get; set; }
    public string? Error { get; set; }
    public List<dynamic> Internships = new();
    public List<dynamic> RequiredSkills = new();
    public HashSet<int> AppliedInternshipIds = new();
    public Dictionary<int, (int Matched, int Required)> SkillMatches = new();

    public InternshipsDirectoryModel(CareerPathDb db)
    {
        _db = db;
    }

    public void OnGet()
    {
        Field = Request.Query["field"].ToString();
        Location = Request.Query["location"].ToString();
        Duration = Request.Query["duration"].ToString();
        SearchTerm = Request.Query["search"].ToString();
        Internships = _db.GetInternshipsFiltered(Field, Location, Duration, SearchTerm);
        RequiredSkills = _db.GetInternshipSkills();
        int uid = PageHelpers.GetUserId(this);
        if (uid > 0 && User.IsInRole("Student"))
        {
            var mine = _db.GetStudentByUserId(uid);
            if (mine.Count > 0)
            {
                int sid = (int)mine[0].studentid;
                foreach (var a in _db.GetApplicationsForStudent(sid))
                {
                    AppliedInternshipIds.Add((int)a.internshipid);
                }
                foreach (var m in _db.GetSkillMatchCounts(sid))
                {
                    SkillMatches[(int)m.internshipid] = ((int)m.matched_count, (int)m.required_count);
                }
            }
        }
    }

    public IActionResult OnPostApply(int internshipId, string? coverLetter)
    {
        if (!User.IsInRole("Student"))
        {
            return RedirectToPage("/Login");
        }
        int uid = PageHelpers.GetUserId(this);
        var students = _db.GetStudentByUserId(uid);
        if (students.Count == 0) return RedirectToPage("/Login");
        int sid = (int)students[0].studentid;
        int applicationId = _db.InsertApplication(sid, internshipId, coverLetter);
        if (applicationId == 0)
        {
            Error = "You have already applied to this internship.";
            OnGet();
            return Page();
        }
        int historyId = _db.InsertStatusHistory(applicationId, "pending");
        _db.InsertNotification(uid, "Your application was submitted and is pending review.", historyId);
        return RedirectToPage("/Student/MyApplications");
    }
}

// ---------- Added for frontend integration ----------

[Authorize(Roles = "Student")]
public class StudentProfileModel : PageModel
{
    private readonly CareerPathDb _db;
    public dynamic Student = null!;
    public dynamic User = null!;
    public List<dynamic> Skills = new();
    public List<dynamic> Courses = new();
    public List<dynamic> Projects = new();
    public List<dynamic> ProjectSkills = new();
    public List<dynamic> Goals = new();
    public List<dynamic> AllSkills = new();
    public List<dynamic> AllCourses = new();
    public string? Error { get; set; }
    public StudentProfileModel(CareerPathDb db) { _db = db; }
    private int StudentId()
    {
        var s = _db.GetStudentByUserId(PageHelpers.GetUserId(this));
        return s.Count > 0 ? (int)s[0].studentid : 0;
    }
    public void OnGet()
    {
        int uid = PageHelpers.GetUserId(this);
        User = _db.GetUserById(uid);
        var students = _db.GetStudentByUserId(uid);
        if (students.Count > 0)
        {
            Student = students[0];
            int sid = (int)Student.studentid;
            Skills = _db.GetStudentSkills(sid);
            Courses = _db.GetStudentCourses(sid);
            Projects = _db.GetStudentProjects(sid);
            Goals = _db.GetStudentGoals(sid);
        }
        ProjectSkills = _db.GetProjectSkills();
        AllSkills = _db.GetSkills();
        AllCourses = _db.GetCourses();
    }
    public IActionResult OnPostUpdateProfile(string major, string gpa, string studyYear, string university)
    {
        var sid = StudentId();
        if (sid == 0) return RedirectToPage("/Student/Profile");
        if (string.IsNullOrWhiteSpace(major) || string.IsNullOrWhiteSpace(university))
        {
            Error = "Major and university are required.";
            OnGet();
            return Page();
        }
        if (!decimal.TryParse(gpa, out var g) || g < 0m || g > 4m)
        {
            Error = "GPA must be a number between 0.00 and 4.00.";
            OnGet();
            return Page();
        }
        if (!int.TryParse(studyYear, out var y) || y < 1 || y > 5)
        {
            Error = "Study year must be between 1 and 5.";
            OnGet();
            return Page();
        }
        _db.UpdateStudentProfile(sid, major.Trim(), g, y, university.Trim());
        return RedirectToPage("/Student/Profile");
    }
    public IActionResult OnPostAddSkill(int skillId, string proficiency)
    {
        var sid = StudentId();
        if (sid > 0 && skillId > 0)
        {
            _db.AddStudentSkill(sid, skillId, string.IsNullOrWhiteSpace(proficiency) ? "Beginner" : proficiency);
        }
        return RedirectToPage("/Student/Profile");
    }
    public IActionResult OnPostAddCustomSkill(string skillName, string skillType, string proficiency)
    {
        var sid = StudentId();
        var name = skillName?.Trim() ?? "";
        if (sid > 0 && name.Length > 0 && name.Length <= 100)
        {
            var allowedTypes = new[] { "Programming", "Soft Skill", "Database", "Framework", "Tool", "Language", "Data", "Design", "Cloud", "Other" };
            string type = allowedTypes.Contains(skillType) ? skillType : "Other";
            var existing = _db.GetSkillByName(name);
            int skillId = existing != null ? (int)existing.skillid : _db.InsertSkill(name, type);
            _db.AddStudentSkill(sid, skillId, string.IsNullOrWhiteSpace(proficiency) ? "Beginner" : proficiency);
        }
        return RedirectToPage("/Student/Profile");
    }
    public IActionResult OnPostDeleteSkill(int skillId)
    {
        var sid = StudentId();
        if (sid > 0 && skillId > 0) _db.DeleteStudentSkill(sid, skillId);
        return RedirectToPage("/Student/Profile");
    }
    public IActionResult OnPostAddCourse(int courseId, string status)
    {
        var sid = StudentId();
        if (sid > 0 && courseId > 0)
        {
            _db.AddStudentCourse(sid, courseId, string.IsNullOrWhiteSpace(status) ? "Completed" : status);
        }
        return RedirectToPage("/Student/Profile");
    }
    public IActionResult OnPostDeleteCourse(int courseId)
    {
        var sid = StudentId();
        if (sid > 0 && courseId > 0) _db.DeleteStudentCourse(sid, courseId);
        return RedirectToPage("/Student/Profile");
    }
    public IActionResult OnPostAddProject(string projectTitle, int[]? skillIds)
    {
        var sid = StudentId();
        if (sid > 0 && !string.IsNullOrWhiteSpace(projectTitle))
        {
            int projectId = _db.AddProject(sid, projectTitle.Trim());
            if (skillIds != null)
            {
                foreach (var sk in skillIds.Distinct())
                {
                    if (sk > 0) _db.InsertProjectSkill(projectId, sk);
                }
            }
        }
        return RedirectToPage("/Student/Profile");
    }
    public IActionResult OnPostDeleteProject(int projectId)
    {
        var sid = StudentId();
        if (sid > 0 && projectId > 0) _db.DeleteProject(projectId, sid);
        return RedirectToPage("/Student/Profile");
    }
    public IActionResult OnPostAddGoal(string goalDescription)
    {
        var sid = StudentId();
        if (sid > 0 && !string.IsNullOrWhiteSpace(goalDescription)) _db.AddCareerGoal(sid, goalDescription.Trim());
        return RedirectToPage("/Student/Profile");
    }
    public IActionResult OnPostDeleteGoal(int goalId)
    {
        var sid = StudentId();
        if (sid > 0 && goalId > 0) _db.DeleteCareerGoal(goalId, sid);
        return RedirectToPage("/Student/Profile");
    }
}

[Authorize(Roles = "CompanyRep")]
public class RecruiterNotificationsModel : PageModel
{
    private readonly CareerPathDb _db;
    private readonly AnnouncementService _announcements;
    public List<dynamic> Notifications = new();
    public List<Announcement> Announcements = new();
    public RecruiterNotificationsModel(CareerPathDb db, AnnouncementService announcements)
    {
        _db = db;
        _announcements = announcements;
    }
    public async Task OnGetAsync()
    {
        Notifications = _db.GetNotifications(PageHelpers.GetUserId(this));
        Announcements = await _announcements.GetForRoleAsync("CompanyRep");
    }
}

[Authorize(Roles = "CompanyRep")]
public class RecruiterCreateEditPostingModel : PageModel
{
    private readonly CareerPathDb _db;
    public dynamic Internship = null!;
    public List<dynamic> Skills = new();
    public List<int> SelectedSkillIds = new();
    public string? Error { get; set; }
    public RecruiterCreateEditPostingModel(CareerPathDb db) { _db = db; }
    public void OnGet()
    {
        Skills = _db.GetSkills();
        if (int.TryParse(Request.Query["internshipId"].ToString(), out var id))
        {
            var found = _db.GetInternshipById(id);
            int? companyId = _db.GetCompanyIdForUser(PageHelpers.GetUserId(this));
            if (found != null && companyId.HasValue && (int)found.companyid == companyId.Value)
            {
                Internship = found;
                SelectedSkillIds = _db.GetSkillsForInternship(id).Select(s => (int)s.skillid).ToList();
            }
        }
    }
    public IActionResult OnPostSave(string positionTitle, string? field, string? locations, string deadline, string duration, string? status, string? description, int[]? skillIds)
    {
        int? companyId = _db.GetCompanyIdForUser(PageHelpers.GetUserId(this));
        if (!companyId.HasValue) return RedirectToPage("/Recruiter/Dashboard");
        if (_db.GetCompanyApprovalStatus(companyId.Value) != "Approved")
        {
            Error = "Your company is not approved yet. An administrator must approve your company before you can post internships.";
            OnGet();
            return Page();
        }
        if (string.IsNullOrWhiteSpace(positionTitle) || !DateTime.TryParse(deadline, out var dl) || !int.TryParse(duration, out var dur))
        {
            Error = "Position title, a valid deadline and duration are required.";
            OnGet();
            return Page();
        }
        if (dur <= 0)
        {
            Error = "Duration must be a positive number of months.";
            OnGet();
            return Page();
        }
        if (dl.Date < DateTime.Today)
        {
            bool unchangedDeadline = false;
            if (int.TryParse(Request.Form["internshipId"].ToString(), out var existingId) && existingId > 0)
            {
                var existing = _db.GetInternshipById(existingId);
                unchangedDeadline = existing != null && dl.Date == ((DateTime)existing.deadline).Date;
            }
            if (!unchangedDeadline)
            {
                Error = "Deadline cannot be in the past.";
                OnGet();
                return Page();
            }
        }
        string st = status == "Closed" ? "Closed" : "Open";
        int internshipId;
        if (int.TryParse(Request.Form["internshipId"].ToString(), out var eid) && eid > 0)
        {
            var existing = _db.GetInternshipById(eid);
            if (existing == null || (int)existing.companyid != companyId.Value) return RedirectToPage("/Recruiter/MyPostings");
            _db.UpdateInternship(eid, positionTitle, field, locations, dl, st, description, dur);
            internshipId = eid;
        }
        else
        {
            internshipId = _db.InsertInternship(companyId.Value, positionTitle, field, locations, dl, st, description, dur);
        }
        _db.DeleteInternshipSkills(internshipId);
        if (skillIds != null)
        {
            foreach (var sk in skillIds.Distinct()) _db.InsertInternshipSkill(internshipId, sk);
        }
        return RedirectToPage("/Recruiter/MyPostings");
    }
    public IActionResult OnPostSetStatus(int internshipId, string status)
    {
        var found = _db.GetInternshipById(internshipId);
        int? companyId = _db.GetCompanyIdForUser(PageHelpers.GetUserId(this));
        if (found != null && companyId.HasValue && (int)found.companyid == companyId.Value && (status == "Open" || status == "Closed"))
        {
            _db.SetInternshipStatus(internshipId, status);
        }
        return RedirectToPage("/Recruiter/MyPostings");
    }
}

[Authorize(Roles = "CompanyRep")]
public class RecruiterApplicantDetailModel : PageModel
{
    private readonly CareerPathDb _db;
    public dynamic Application = null!;
    public dynamic Student = null!;
    public List<dynamic> Skills = new();
    public List<dynamic> Courses = new();
    public List<dynamic> Projects = new();
    public List<dynamic> ProjectSkills = new();
    public List<dynamic> Goals = new();
    public List<dynamic> RequiredSkills = new();
    public RecruiterApplicantDetailModel(CareerPathDb db) { _db = db; }
    public void OnGet()
    {
        if (!int.TryParse(Request.Query["applicationId"].ToString(), out var id)) return;
        Application = _db.GetApplicationById(id);
        if (Application == null) return;
        int sid = (int)Application.studentid;
        Student = _db.GetStudentByStudentId(sid);
        Skills = _db.GetStudentSkills(sid);
        Courses = _db.GetStudentCourses(sid);
        Projects = _db.GetStudentProjects(sid);
        ProjectSkills = _db.GetProjectSkills();
        Goals = _db.GetStudentGoals(sid);
        RequiredSkills = _db.GetSkillsForInternship((int)Application.internshipid);
    }
    public IActionResult OnPostUpdateStatus(int applicationId, string status)
    {
        var application = _db.GetApplicationById(applicationId);
        if (application == null) return RedirectToPage("/Recruiter/Dashboard");
        int? companyId = _db.GetCompanyIdForUser(PageHelpers.GetUserId(this));
        if (!companyId.HasValue || (int)application.companyid != companyId.Value) return RedirectToPage("/Recruiter/Dashboard");
        var allowed = new[] { "pending", "Under Review", "Accepted", "Rejected", "Withdrawn" };
        if (!allowed.Contains(status)) status = "Under Review";
        int historyId = _db.UpdateApplicationStatus(applicationId, status);
        _db.InsertNotification((int)application.student_userid, $"Your application for '{application.position_title}' is now: {status}.", historyId);
        return RedirectToPage("/Recruiter/ApplicantDetail", new { applicationId });
    }
}

[Authorize(Roles = "CompanyRep")]
public class RecruiterPostingStatisticsModel : PageModel
{
    private readonly CareerPathDb _db;
    public dynamic Internship = null!;
    public List<dynamic> Applications = new();
    public RecruiterPostingStatisticsModel(CareerPathDb db) { _db = db; }
    public void OnGet()
    {
        if (!int.TryParse(Request.Query["internshipId"].ToString(), out var id)) return;
        Internship = _db.GetInternshipById(id);
        Applications = _db.GetApplicationsForInternship(id);
    }
}

[Authorize(Roles = "Admin")]
public class AdminAdminsModel : PageModel
{
    private readonly CareerPathDb _db;
    public List<dynamic> Admins = new();
    public string? Error { get; set; }
    public AdminAdminsModel(CareerPathDb db) { _db = db; }
    public void OnGet() { Admins = _db.GetUsers().Where(u => (string)u.role == "Admin").ToList(); }
    public IActionResult OnPostCreate(string name, string email, string password)
    {
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            Error = "Name, email and password are required.";
            OnGet();
            return Page();
        }
        if (!AuthHelper.IsValidEmail(email))
        {
            Error = "Please enter a valid email address.";
            OnGet();
            return Page();
        }
        if (password.Length < 6)
        {
            Error = "Password must be at least 6 characters.";
            OnGet();
            return Page();
        }
        if (_db.GetUserByEmail(email.Trim()) != null)
        {
            Error = "An account with this email already exists.";
            OnGet();
            return Page();
        }
        int adminUserId = _db.InsertUser(name, email, AuthHelper.HashPassword(password), "Admin", "Active");
        _db.InsertAdministrator(adminUserId);
        return RedirectToPage("/Admin/Admins");
    }
}

[Authorize(Roles = "Admin")]
public class AdminApplicationsModel : PageModel
{
    private readonly CareerPathDb _db;
    public List<dynamic> Applications = new();
    public string? SearchTerm { get; set; }
    public AdminApplicationsModel(CareerPathDb db) { _db = db; }
    public void OnGet()
    {
        SearchTerm = Request.Query["search"].ToString();
        Applications = _db.GetAllApplications(SearchTerm);
    }
}
