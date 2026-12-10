using Dapper;
using Microsoft.Data.SqlClient;

namespace CareerPath.Data;

public class CareerPathDb
{
    private readonly string _connectionString;

    public CareerPathDb(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("CareerPath")
            ?? throw new InvalidOperationException("Connection string 'CareerPath' was not found.");
    }

    private List<dynamic> Query(string sql, object? param = null)
    {
        using var connection = new SqlConnection(_connectionString);
        connection.Open();
        return connection.Query(sql, param).ToList();
    }

    private dynamic QuerySingle(string sql, object? param = null)
    {
        using var connection = new SqlConnection(_connectionString);
        connection.Open();
        return connection.QuerySingle(sql, param);
    }

    // ---------- Auth ----------

    public List<dynamic> GetUsers()
    {
        return Query("SELECT userid, name, email, password, role, accountstatus FROM Users ORDER BY userid");
    }

    public dynamic GetUserByEmail(string email)
    {
        var rows = Query("SELECT userid, name, email, password, role, accountstatus FROM Users WHERE email = @email", new { email });
        return rows.Count > 0 ? rows[0] : null!;
    }

    public dynamic GetUserByEmailAndPassword(string email, string password)
    {
        var rows = Query("SELECT userid, name, email, password, role, accountstatus FROM Users WHERE email = @email AND password = @password", new { email, password });
        return rows.Count > 0 ? rows[0] : null!;
    }

    // ---------- Student ----------

    public List<dynamic> GetStudentByUserId(int userId)
    {
        return Query("SELECT s.studentid, s.userid, s.major, s.gpa, s.study_year, s.university FROM Student s WHERE s.userid = @userid", new { userid = userId });
    }

    public List<dynamic> GetStudentSkills(int studentId)
    {
        return Query("SELECT sh.studentid, sh.skillid, sh.SkillProficiency, sk.skill_name FROM HasSkill sh JOIN Skill sk ON sk.skillid = sh.skillid WHERE sh.studentid = @studentid ORDER BY sh.studentid, sk.skill_name", new { studentid = studentId });
    }

    public List<dynamic> GetStudentCourses(int studentId)
    {
        return Query("SELECT t.studentid, t.courseid, t.status, c.course_name FROM Takes t JOIN Course c ON c.courseid = t.courseid WHERE t.studentid = @studentid ORDER BY t.studentid, c.course_name", new { studentid = studentId });
    }

    public List<dynamic> GetStudentProjects(int studentId)
    {
        return Query("SELECT projectid, studentid, project_title FROM Project WHERE studentid = @studentid ORDER BY projectid", new { studentid = studentId });
    }

    public List<dynamic> GetStudentGoals(int studentId)
    {
        return Query("SELECT goalid, studentid, goal_description FROM CareerGoal WHERE studentid = @studentid ORDER BY goalid", new { studentid = studentId });
    }

    public List<dynamic> GetApplicationsForStudent(int studentId)
    {
        return Query("SELECT applicationid, studentid, internshipid, submitted_at, cover_letter, current_status FROM Application WHERE studentid = @studentid ORDER BY applicationid", new { studentid = studentId });
    }

    public List<dynamic> GetApplicationStatuses()
    {
        return Query("SELECT historyid, applicationid, status, date_time_stamp FROM ApplicationStatusHistory ORDER BY historyid");
    }

    public List<dynamic> GetNotifications(int userId)
    {
        return Query("SELECT notificationid, userid, messagetext, send_date_time FROM AppNotification WHERE userid = @userid ORDER BY notificationid", new { userid = userId });
    }

    // ---------- Company / Recruiter ----------

    public List<dynamic> GetCompanies()
    {
        return Query("SELECT companyid, company_name, industry, approval_status, website FROM Company ORDER BY companyid");
    }

    public List<dynamic> GetCompanyReps()
    {
        return Query("SELECT cr.repid, cr.companyid, cr.userid FROM CompanyRepresentative cr ORDER BY cr.repid");
    }

    public List<dynamic> GetInternships()
    {
        return Query("SELECT i.internshipid, i.position_title, i.field, i.locations, i.deadline, i.status, i.description, i.duration, c.company_name FROM Internship i JOIN Company c ON c.companyid = i.companyid ORDER BY i.internshipid");
    }

    public List<dynamic> GetInternshipsFiltered(string? field, string? location, string? duration)
    {
        var sql = "SELECT i.internshipid, i.position_title, i.field, i.locations, i.deadline, i.status, i.description, i.duration, c.company_name FROM Internship i JOIN Company c ON c.companyid = i.companyid WHERE 1=1";
        var parameters = new Dictionary<string, object?>();
        if (!string.IsNullOrWhiteSpace(field))
        {
            sql += " AND i.field LIKE ('%' + @field + '%')";
            parameters["@field"] = field;
        }
        if (!string.IsNullOrWhiteSpace(location))
        {
            sql += " AND i.locations LIKE ('%' + @location + '%')";
            parameters["@location"] = location;
        }
        if (!string.IsNullOrWhiteSpace(duration))
        {
            sql += " AND i.duration = @duration";
            parameters["@duration"] = int.Parse(duration);
        }
        sql += " ORDER BY i.internshipid";
        return Query(sql, parameters);
    }

    public List<dynamic> GetInternshipSkills()
    {
        return Query("SELECT r.internshipid, sk.skill_name FROM Requires r JOIN Skill sk ON sk.skillid = r.skillid ORDER BY r.internshipid, sk.skill_name");
    }

    public List<dynamic> GetApplicationsForInternship(int internshipId)
    {
        return Query("SELECT applicationid, studentid, internshipid, submitted_at, cover_letter, current_status FROM Application WHERE internshipid = @internshipid ORDER BY applicationid", new { internshipid = internshipId });
    }

    // ---------- Admin reports ----------

    public List<dynamic> GetApplicantsPerInternship()
    {
        return Query("SELECT i.internshipid, i.position_title, count(DISTINCT a.applicationid) AS applicant_count FROM Internship i LEFT JOIN Application a ON a.internshipid = i.internshipid GROUP BY i.internshipid, i.position_title ORDER BY i.internshipid");
    }

    public List<dynamic> GetMostRequiredSkills()
    {
        return Query("SELECT sk.skill_name, count(*) AS required_by_internship_count FROM Requires r JOIN Skill sk ON sk.skillid = r.skillid GROUP BY sk.skill_name ORDER BY required_by_internship_count DESC, sk.skill_name");
    }

    public List<dynamic> GetUserRoleCounts()
    {
        return Query("SELECT role, count(*) AS user_count FROM Users GROUP BY role ORDER BY role");
    }

    public List<dynamic> GetAccountStatusCounts()
    {
        return Query("SELECT accountstatus, count(*) AS user_count FROM Users GROUP BY accountstatus ORDER BY accountstatus");
    }

    public List<dynamic> GetCompanyApprovalCounts()
    {
        return Query("SELECT approval_status, count(*) AS company_count FROM Company GROUP BY approval_status ORDER BY approval_status");
    }

    public int? GetCompanyIdForUser(int userId)
    {
        using var connection = new SqlConnection(_connectionString);
        connection.Open();
        var id = connection.QueryFirstOrDefault<int>("SELECT cr.companyid FROM CompanyRepresentative cr WHERE cr.userid = @userid", new { userid = userId });
        return id > 0 ? id : null;
    }

    public List<dynamic> GetInternshipsForCompany(int companyId)
    {
        return Query("SELECT i.internshipid, i.position_title, i.field, i.locations, i.deadline, i.status, i.description, i.duration, c.company_name FROM Internship i JOIN Company c ON c.companyid = i.companyid WHERE i.companyid = @companyid ORDER BY i.internshipid", new { companyid = companyId });
    }

    // ---------- Registration ----------

    public int InsertUser(string name, string email, string password, string role, string accountstatus)
    {
        using var connection = new SqlConnection(_connectionString);
        connection.Open();
        var id = connection.ExecuteScalar<int>("INSERT INTO Users (name, email, password, role, accountstatus) VALUES (@name, @email, @password, @role, @accountstatus); SELECT CAST(scope_identity() AS int);", new { name, email, password, role, accountstatus });
        return id;
    }

    public int InsertStudent(int userid, string major, decimal gpa, int study_year, string university)
    {
        using var connection = new SqlConnection(_connectionString);
        connection.Open();
        var id = connection.ExecuteScalar<int>("INSERT INTO Student (userid, major, gpa, study_year, university) VALUES (@userid, @major, @gpa, @study_year, @university); SELECT CAST(scope_identity() AS int);", new { userid, major, gpa, study_year, university });
        return id;
    }

    public int InsertCompany(string company_name, string industry, string approval_status, string? website)
    {
        using var connection = new SqlConnection(_connectionString);
        connection.Open();
        var id = connection.ExecuteScalar<int>("INSERT INTO Company (company_name, industry, approval_status, website) VALUES (@company_name, @industry, @approval_status, @website); SELECT CAST(scope_identity() AS int);", new { company_name, industry, approval_status, website });
        return id;
    }

    public int InsertCompanyRepresentative(int companyid, int userid)
    {
        using var connection = new SqlConnection(_connectionString);
        connection.Open();
        var id = connection.ExecuteScalar<int>("INSERT INTO CompanyRepresentative (companyid, userid) VALUES (@companyid, @userid); SELECT CAST(scope_identity() AS int);", new { companyid, userid });
        return id;
    }

    // ---------- Misc ----------

    public List<dynamic> GetSkills()
    {
        return Query("SELECT skillid, skill_name, skill_type FROM Skill ORDER BY skillid");
    }

    public List<dynamic> GetCourses()
    {
        return Query("SELECT courseid, course_name FROM Course ORDER BY courseid");
    }

    public List<dynamic> GetAllNotifications()
    {
        return Query("SELECT notificationid, historyid, userid, messagetext, send_date_time FROM AppNotification ORDER BY notificationid");
    }

    public dynamic GetUserById(int userId)
    {
        var rows = Query("SELECT userid, name, email, password, role, accountstatus FROM Users WHERE userid = @userid", new { userid = userId });
        return rows.Count > 0 ? rows[0] : null!;
    }

    public void UpdatePassword(int userId, string newPassword)
    {
        using var connection = new SqlConnection(_connectionString);
        connection.Open();
        connection.Execute("UPDATE Users SET password = @password WHERE userid = @userid", new { password = newPassword, userid = userId });
    }
}
