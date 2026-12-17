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

    public List<dynamic> GetUsers(string? searchTerm = null)
    {
        var sql = "SELECT userid, name, email, password, role, accountstatus FROM Users WHERE 1=1";
        var parameters = new Dictionary<string, object?>();
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            sql += " AND (name LIKE ('%' + @search + '%') OR email LIKE ('%' + @search + '%') OR role LIKE ('%' + @search + '%'))";
            parameters["@search"] = searchTerm.Trim();
        }
        sql += " ORDER BY userid";
        return Query(sql, parameters);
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
        return Query(@"SELECT a.applicationid, a.studentid, a.internshipid, a.submitted_at, a.cover_letter, a.current_status,
            i.position_title, c.company_name
            FROM Application a
            JOIN Internship i ON i.internshipid = a.internshipid
            JOIN Company c ON c.companyid = i.companyid
            WHERE a.studentid = @studentid ORDER BY a.applicationid", new { studentid = studentId });
    }

    public List<dynamic> GetApplicationStatuses()
    {
        return Query("SELECT historyid, applicationid, status, date_time_stamp FROM ApplicationStatusHistory ORDER BY historyid");
    }

    public List<dynamic> GetNotifications(int userId)
    {
        return Query("SELECT notificationid, userid, messagetext, send_date_time FROM AppNotification WHERE userid = @userid AND historyid IS NOT NULL ORDER BY send_date_time DESC, notificationid DESC", new { userid = userId });
    }

    // ---------- Company / Recruiter ----------

    public List<dynamic> GetCompanies()
    {
        return Query("SELECT companyid, company_name, industry, approval_status, website FROM Company ORDER BY companyid");
    }

    public List<dynamic> GetCompanyReps()
    {
        return Query(@"SELECT cr.repid, cr.companyid, cr.userid, u.name, u.email, c.company_name
            FROM CompanyRepresentative cr
            JOIN Users u ON u.userid = cr.userid
            JOIN Company c ON c.companyid = cr.companyid
            ORDER BY cr.repid");
    }

    public void UpdateCompanyProfile(int companyId, string companyName, string industry, string? website)
    {
        Execute("UPDATE Company SET company_name = @company_name, industry = @industry, website = @website WHERE companyid = @companyid",
            new { company_name = companyName, industry, website, companyid = companyId });
    }

    public void UpdateSkill(int skillId, string skillName, string skillType)
    {
        Execute("UPDATE Skill SET skill_name = @skill_name, skill_type = @skill_type WHERE skillid = @skillid",
            new { skill_name = skillName, skill_type = skillType, skillid = skillId });
    }

    public void UpdateCourse(int courseId, string courseName)
    {
        Execute("UPDATE Course SET course_name = @course_name WHERE courseid = @courseid",
            new { course_name = courseName, courseid = courseId });
    }

    public List<dynamic> GetInternships(string? searchTerm = null)
    {
        var sql = "SELECT i.internshipid, i.position_title, i.field, i.locations, i.deadline, i.status, i.description, i.duration, c.company_name FROM Internship i JOIN Company c ON c.companyid = i.companyid WHERE 1=1";
        var parameters = new Dictionary<string, object?>();
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            sql += " AND (i.position_title LIKE ('%' + @search + '%') OR c.company_name LIKE ('%' + @search + '%') OR i.field LIKE ('%' + @search + '%') OR i.locations LIKE ('%' + @search + '%'))";
            parameters["@search"] = searchTerm.Trim();
        }
        sql += " ORDER BY i.internshipid";
        return Query(sql, parameters);
    }

    public List<dynamic> GetInternshipsFiltered(string? field, string? location, string? duration, string? searchTerm = null)
    {
        var sql = "SELECT i.internshipid, i.position_title, i.field, i.locations, i.deadline, i.status, i.description, i.duration, c.company_name FROM Internship i JOIN Company c ON c.companyid = i.companyid WHERE i.status = 'Open'";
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
        if (!string.IsNullOrWhiteSpace(duration) && int.TryParse(duration, out var durationValue))
        {
            sql += " AND i.duration = @duration";
            parameters["@duration"] = durationValue;
        }
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            sql += " AND (i.position_title LIKE ('%' + @search + '%') OR c.company_name LIKE ('%' + @search + '%') OR i.field LIKE ('%' + @search + '%') OR i.locations LIKE ('%' + @search + '%'))";
            parameters["@search"] = searchTerm.Trim();
        }
        sql += " ORDER BY i.internshipid";
        return Query(sql, parameters);
    }

    public List<dynamic> GetInternshipSkills()
    {
        return Query("SELECT r.internshipid, sk.skill_name FROM Requires r JOIN Skill sk ON sk.skillid = r.skillid ORDER BY r.internshipid, sk.skill_name");
    }

    public List<dynamic> GetSkillMatchCounts(int studentId)
    {
        return Query(@"SELECT r.internshipid,
            COUNT(DISTINCT CASE WHEN hs.skillid IS NOT NULL THEN r.skillid END) AS matched_count,
            COUNT(DISTINCT r.skillid) AS required_count
            FROM Requires r
            LEFT JOIN HasSkill hs ON hs.skillid = r.skillid AND hs.studentid = @studentid
            GROUP BY r.internshipid", new { studentid = studentId });
    }

    public List<dynamic> GetProjectSkills()
    {
        return Query("SELECT d.projectid, d.skillid, sk.skill_name FROM Demonstrates d JOIN Skill sk ON sk.skillid = d.skillid ORDER BY d.projectid, sk.skill_name");
    }

    public List<dynamic> GetApplicationsForInternship(int internshipId, string? searchTerm = null)
    {
        var sql = @"SELECT a.applicationid, a.studentid, a.internshipid, a.submitted_at, a.cover_letter, a.current_status,
            u.name AS student_name, u.email AS student_email, s.major, s.gpa, s.study_year, s.university
            FROM Application a
            JOIN Student s ON s.studentid = a.studentid
            JOIN Users u ON u.userid = s.userid
            WHERE a.internshipid = @internshipid";
        var parameters = new Dictionary<string, object?> { ["@internshipid"] = internshipId };
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            sql += " AND (u.name LIKE ('%' + @search + '%') OR u.email LIKE ('%' + @search + '%') OR s.major LIKE ('%' + @search + '%'))";
            parameters["@search"] = searchTerm.Trim();
        }
        sql += " ORDER BY a.applicationid";
        return Query(sql, parameters);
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

    public List<dynamic> GetInternshipsForCompany(int companyId, string? searchTerm = null)
    {
        var sql = "SELECT i.internshipid, i.position_title, i.field, i.locations, i.deadline, i.status, i.description, i.duration, c.company_name FROM Internship i JOIN Company c ON c.companyid = i.companyid WHERE i.companyid = @companyid";
        var parameters = new Dictionary<string, object?> { ["@companyid"] = companyId };
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            sql += " AND (i.position_title LIKE ('%' + @search + '%') OR i.field LIKE ('%' + @search + '%') OR i.locations LIKE ('%' + @search + '%'))";
            parameters["@search"] = searchTerm.Trim();
        }
        sql += " ORDER BY i.internshipid";
        return Query(sql, parameters);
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

    public int InsertAdministrator(int userid)
    {
        using var connection = new SqlConnection(_connectionString);
        connection.Open();
        var id = connection.ExecuteScalar<int>("INSERT INTO Administrator (userid) VALUES (@userid); SELECT CAST(scope_identity() AS int);", new { userid });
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

    // ---------- Integration writes (added for frontend-backend unification) ----------

    private int ExecuteScalarInt(string sql, object? param = null)
    {
        using var connection = new SqlConnection(_connectionString);
        connection.Open();
        return connection.ExecuteScalar<int>(sql, param);
    }

    private void Execute(string sql, object? param = null)
    {
        using var connection = new SqlConnection(_connectionString);
        connection.Open();
        connection.Execute(sql, param);
    }

    public int InsertApplication(int studentId, int internshipId, string? coverLetter)
    {
        using var connection = new SqlConnection(_connectionString);
        connection.Open();
        var existing = connection.ExecuteScalar<int>(
            "SELECT COUNT(*) FROM Application WHERE studentid = @studentid AND internshipid = @internshipid",
            new { studentid = studentId, internshipid = internshipId });
        if (existing > 0) return 0;
        return connection.ExecuteScalar<int>(
            "INSERT INTO Application (studentid, internshipid, submitted_at, cover_letter, current_status) VALUES (@studentid, @internshipid, GETDATE(), @cover, 'pending'); SELECT CAST(scope_identity() AS int)",
            new { studentid = studentId, internshipid = internshipId, cover = coverLetter });
    }

    public int InsertStatusHistory(int applicationId, string status)
    {
        return ExecuteScalarInt(
            "INSERT INTO ApplicationStatusHistory (applicationid, date_time_stamp, status) VALUES (@applicationid, GETDATE(), @status); SELECT CAST(scope_identity() AS int)",
            new { applicationid = applicationId, status });
    }

    public int UpdateApplicationStatus(int applicationId, string status)
    {
        using var connection = new SqlConnection(_connectionString);
        connection.Open();
        connection.Execute("UPDATE Application SET current_status = @status WHERE applicationid = @applicationid",
            new { status, applicationid = applicationId });
        return connection.ExecuteScalar<int>(
            "INSERT INTO ApplicationStatusHistory (applicationid, date_time_stamp, status) VALUES (@applicationid, GETDATE(), @status); SELECT CAST(scope_identity() AS int)",
            new { applicationid = applicationId, status });
    }

    public void InsertNotification(int userId, string message, int? historyId)
    {
        Execute("INSERT INTO AppNotification (historyid, userid, messagetext, send_date_time) VALUES (@historyid, @userid, @message, GETDATE())",
            new { historyid = historyId, userid = userId, message });
    }

    public dynamic GetInternshipById(int internshipId)
    {
        var rows = Query("SELECT i.internshipid, i.companyid, i.position_title, i.field, i.locations, i.deadline, i.status, i.description, i.duration, c.company_name FROM Internship i JOIN Company c ON c.companyid = i.companyid WHERE i.internshipid = @internshipid", new { internshipid = internshipId });
        return rows.Count > 0 ? rows[0] : null!;
    }

    public int InsertInternship(int companyId, string positionTitle, string? field, string? locations, DateTime deadline, string status, string? description, int duration)
    {
        return ExecuteScalarInt(
            "INSERT INTO Internship (companyid, position_title, field, locations, deadline, status, description, duration) VALUES (@companyid, @position_title, @field, @locations, @deadline, @status, @description, @duration); SELECT CAST(scope_identity() AS int)",
            new { companyid = companyId, position_title = positionTitle, field, locations, deadline, status, description, duration });
    }

    public void UpdateInternship(int internshipId, string positionTitle, string? field, string? locations, DateTime deadline, string status, string? description, int duration)
    {
        Execute("UPDATE Internship SET position_title = @position_title, field = @field, locations = @locations, deadline = @deadline, status = @status, description = @description, duration = @duration WHERE internshipid = @internshipid",
            new { position_title = positionTitle, field, locations, deadline, status, description, duration, internshipid = internshipId });
    }

    public void SetInternshipStatus(int internshipId, string status)
    {
        Execute("UPDATE Internship SET status = @status WHERE internshipid = @internshipid", new { status, internshipid = internshipId });
    }

    public void DeleteInternshipSkills(int internshipId)
    {
        Execute("DELETE FROM Requires WHERE internshipid = @internshipid", new { internshipid = internshipId });
    }

    public void InsertInternshipSkill(int internshipId, int skillId)
    {
        Execute("INSERT INTO Requires (internshipid, skillid) VALUES (@internshipid, @skillid)", new { internshipid = internshipId, skillid = skillId });
    }

    public List<dynamic> GetSkillsForInternship(int internshipId)
    {
        return Query("SELECT sk.skillid, sk.skill_name FROM Requires r JOIN Skill sk ON sk.skillid = r.skillid WHERE r.internshipid = @internshipid ORDER BY sk.skill_name", new { internshipid = internshipId });
    }

    public dynamic GetApplicationById(int applicationId)
    {
        var rows = Query(@"SELECT a.applicationid, a.studentid, a.internshipid, a.submitted_at, a.cover_letter, a.current_status,
            i.position_title, i.companyid, c.company_name, u.userid AS student_userid, u.name AS student_name, u.email AS student_email
            FROM Application a
            JOIN Internship i ON i.internshipid = a.internshipid
            JOIN Company c ON c.companyid = i.companyid
            JOIN Student s ON s.studentid = a.studentid
            JOIN Users u ON u.userid = s.userid
            WHERE a.applicationid = @applicationid", new { applicationid = applicationId });
        return rows.Count > 0 ? rows[0] : null!;
    }

    public dynamic GetStudentByStudentId(int studentId)
    {
        var rows = Query(@"SELECT s.studentid, s.userid, s.major, s.gpa, s.study_year, s.university, u.name, u.email
            FROM Student s JOIN Users u ON u.userid = s.userid WHERE s.studentid = @studentid", new { studentid = studentId });
        return rows.Count > 0 ? rows[0] : null!;
    }

    public List<dynamic> GetAllApplications(string? searchTerm = null)
    {
        var sql = @"SELECT a.applicationid, a.studentid, a.internshipid, a.submitted_at, a.current_status,
            i.position_title, c.company_name, u.name AS student_name, u.email AS student_email
            FROM Application a
            JOIN Internship i ON i.internshipid = a.internshipid
            JOIN Company c ON c.companyid = i.companyid
            JOIN Student s ON s.studentid = a.studentid
            JOIN Users u ON u.userid = s.userid
            WHERE 1=1";
        var parameters = new Dictionary<string, object?>();
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            sql += " AND (u.name LIKE ('%' + @search + '%') OR u.email LIKE ('%' + @search + '%') OR i.position_title LIKE ('%' + @search + '%') OR c.company_name LIKE ('%' + @search + '%') OR a.current_status LIKE ('%' + @search + '%'))";
            parameters["@search"] = searchTerm.Trim();
        }
        sql += " ORDER BY a.applicationid";
        return Query(sql, parameters);
    }

    public void UpdateCompanyApproval(int companyId, string status)
    {
        Execute("UPDATE Company SET approval_status = @status WHERE companyid = @companyid", new { status, companyid = companyId });
    }

    public string? GetCompanyApprovalStatus(int companyId)
    {
        var rows = Query("SELECT approval_status FROM Company WHERE companyid = @companyid", new { companyid = companyId });
        return rows.Count > 0 ? (string)rows[0].approval_status : null;
    }

    public void SetCompanyRepAccountStatus(int companyId, string accountStatus)
    {
        Execute("UPDATE Users SET accountstatus = @status WHERE role = 'CompanyRep' AND userid IN (SELECT userid FROM CompanyRepresentative WHERE companyid = @companyid)",
            new { status = accountStatus, companyid = companyId });
    }

    public void UpdateAccountStatus(int userId, string status)
    {
        Execute("UPDATE Users SET accountstatus = @status WHERE userid = @userid", new { status, userid = userId });
    }

    public int InsertSkill(string skillName, string skillType)
    {
        return ExecuteScalarInt("INSERT INTO Skill (skill_name, skill_type) VALUES (@skill_name, @skill_type); SELECT CAST(scope_identity() AS int)", new { skill_name = skillName, skill_type = skillType });
    }

    public void DeleteSkill(int skillId)
    {
        Execute("DELETE FROM Demonstrates WHERE skillid = @skillid; DELETE FROM Requires WHERE skillid = @skillid; DELETE FROM HasSkill WHERE skillid = @skillid; DELETE FROM Skill WHERE skillid = @skillid", new { skillid = skillId });
    }

    public int InsertCourse(string courseName)
    {
        return ExecuteScalarInt("INSERT INTO Course (course_name) VALUES (@course_name); SELECT CAST(scope_identity() AS int)", new { course_name = courseName });
    }

    public void DeleteCourse(int courseId)
    {
        Execute("DELETE FROM Takes WHERE courseid = @courseid; DELETE FROM Course WHERE courseid = @courseid", new { courseid = courseId });
    }

    public void UpdateStudentProfile(int studentId, string major, decimal gpa, int studyYear, string university)
    {
        Execute("UPDATE Student SET major = @major, gpa = @gpa, study_year = @study_year, university = @university WHERE studentid = @studentid",
            new { major, gpa, study_year = studyYear, university, studentid = studentId });
    }

    public bool AddStudentSkill(int studentId, int skillId, string proficiency)
    {
        var existing = Query("SELECT COUNT(*) AS c FROM HasSkill WHERE studentid = @studentid AND skillid = @skillid",
            new { studentid = studentId, skillid = skillId });
        if ((int)existing[0].c > 0) return false;
        Execute("INSERT INTO HasSkill (studentid, skillid, SkillProficiency) VALUES (@studentid, @skillid, @proficiency)",
            new { studentid = studentId, skillid = skillId, proficiency });
        return true;
    }

    public dynamic GetSkillByName(string skillName)
    {
        var rows = Query("SELECT skillid, skill_name, skill_type FROM Skill WHERE LOWER(skill_name) = LOWER(@skillName)", new { skillName });
        return rows.Count > 0 ? rows[0] : null!;
    }

    public void DeleteStudentSkill(int studentId, int skillId)
    {
        Execute("DELETE FROM HasSkill WHERE studentid = @studentid AND skillid = @skillid",
            new { studentid = studentId, skillid = skillId });
    }

    public void DeleteStudentCourse(int studentId, int courseId)
    {
        Execute("DELETE FROM Takes WHERE studentid = @studentid AND courseid = @courseid",
            new { studentid = studentId, courseid = courseId });
    }

    public bool AddStudentCourse(int studentId, int courseId, string status)
    {
        var existing = Query("SELECT COUNT(*) AS c FROM Takes WHERE studentid = @studentid AND courseid = @courseid",
            new { studentid = studentId, courseid = courseId });
        if ((int)existing[0].c > 0) return false;
        Execute("INSERT INTO Takes (studentid, courseid, status) VALUES (@studentid, @courseid, @status)",
            new { studentid = studentId, courseid = courseId, status });
        return true;
    }

    public int AddProject(int studentId, string projectTitle)
    {
        return ExecuteScalarInt("INSERT INTO Project (studentid, project_title) VALUES (@studentid, @project_title); SELECT CAST(scope_identity() AS int)",
            new { studentid = studentId, project_title = projectTitle });
    }

    public void DeleteProject(int projectId, int studentId)
    {
        Execute("DELETE FROM Demonstrates WHERE projectid = @projectid; DELETE FROM Project WHERE projectid = @projectid AND studentid = @studentid",
            new { projectid = projectId, studentid = studentId });
    }

    public void DeleteCareerGoal(int goalId, int studentId)
    {
        Execute("DELETE FROM CareerGoal WHERE goalid = @goalid AND studentid = @studentid",
            new { goalid = goalId, studentid = studentId });
    }

    public void InsertProjectSkill(int projectId, int skillId)
    {
        Execute("INSERT INTO Demonstrates (projectid, skillid) SELECT @projectid, @skillid WHERE NOT EXISTS (SELECT 1 FROM Demonstrates WHERE projectid = @projectid AND skillid = @skillid)",
            new { projectid = projectId, skillid = skillId });
    }

    public void AddCareerGoal(int studentId, string goalDescription)
    {
        ExecuteScalarInt("INSERT INTO CareerGoal (studentid, goal_description) VALUES (@studentid, @goal_description); SELECT CAST(scope_identity() AS int)",
            new { studentid = studentId, goal_description = goalDescription });
    }

    // ---------- Broadcast announcements (AppNotification rows with historyid IS NULL) ----------

    public List<dynamic> GetBroadcastNotifications()
    {
        return Query("SELECT n.notificationid, n.userid, n.messagetext, n.send_date_time, u.role FROM AppNotification n JOIN Users u ON u.userid = n.userid WHERE n.historyid IS NULL ORDER BY n.send_date_time DESC, n.notificationid DESC");
    }

    public List<dynamic> GetBroadcastRecipientIds(string audience)
    {
        if (audience == "Students")
        {
            return Query("SELECT userid FROM Users WHERE role = 'Student' ORDER BY userid");
        }
        if (audience == "Recruiters")
        {
            return Query("SELECT userid FROM Users WHERE role = 'CompanyRep' ORDER BY userid");
        }
        return Query("SELECT userid FROM Users WHERE role IN ('Student', 'CompanyRep') ORDER BY userid");
    }

    public void InsertBroadcastNotification(int userId, string message, DateTime sendDateTime)
    {
        Execute("INSERT INTO AppNotification (historyid, userid, messagetext, send_date_time) VALUES (NULL, @userid, @message, @send_date_time)",
            new { userid = userId, message, send_date_time = sendDateTime });
    }

    public int DeleteBroadcastGroup(string message, DateTime sendDateTime)
    {
        using var connection = new SqlConnection(_connectionString);
        connection.Open();
        return connection.Execute("DELETE FROM AppNotification WHERE historyid IS NULL AND messagetext = @message AND send_date_time = @send_date_time",
            new { message, send_date_time = sendDateTime });
    }
}
