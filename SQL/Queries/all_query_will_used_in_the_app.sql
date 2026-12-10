--///////////////////////////////////////////////////////////////////////////
-- CAREERPATH - ALL QUERIES USED IN THE APPLICATION
-- Source: MyWebApp/Data/CareerPathDb.cs (Dapper + Microsoft.Data.SqlClient)
-- Every SQL statement executed by the app, copied per data-access method.
-- Parameters are the @named parameters passed by Dapper in the C# code.
-- NOTE: methods that build SQL conditionally (search filters etc.) have
-- their appended fragments joined here into one complete statement;
-- in the app each AND ... fragment is only added when its filter is set.
--///////////////////////////////////////////////////////////////////////////

use CareerPath;
go

-- ----------------------------------------------------------------------
-- GetUsers
-- ----------------------------------------------------------------------
SELECT userid, name, email, password, role, accountstatus FROM Users WHERE 1=1 AND (name LIKE ('%' + @search + '%') OR email LIKE ('%' + @search + '%') OR role LIKE ('%' + @search + '%')) ORDER BY userid;

-- ----------------------------------------------------------------------
-- GetUserByEmail
-- ----------------------------------------------------------------------
SELECT userid, name, email, password, role, accountstatus FROM Users WHERE email = @email;

-- ----------------------------------------------------------------------
-- GetUserByEmailAndPassword
-- ----------------------------------------------------------------------
SELECT userid, name, email, password, role, accountstatus FROM Users WHERE email = @email AND password = @password;

-- ----------------------------------------------------------------------
-- GetStudentByUserId
-- ----------------------------------------------------------------------
SELECT s.studentid, s.userid, s.major, s.gpa, s.study_year, s.university FROM Student s WHERE s.userid = @userid;

-- ----------------------------------------------------------------------
-- GetStudentSkills
-- ----------------------------------------------------------------------
SELECT sh.studentid, sh.skillid, sh.SkillProficiency, sk.skill_name FROM HasSkill sh JOIN Skill sk ON sk.skillid = sh.skillid WHERE sh.studentid = @studentid ORDER BY sh.studentid, sk.skill_name;

-- ----------------------------------------------------------------------
-- GetStudentCourses
-- ----------------------------------------------------------------------
SELECT t.studentid, t.courseid, t.status, c.course_name FROM Takes t JOIN Course c ON c.courseid = t.courseid WHERE t.studentid = @studentid ORDER BY t.studentid, c.course_name;

-- ----------------------------------------------------------------------
-- GetStudentProjects
-- ----------------------------------------------------------------------
SELECT projectid, studentid, project_title FROM Project WHERE studentid = @studentid ORDER BY projectid;

-- ----------------------------------------------------------------------
-- GetStudentGoals
-- ----------------------------------------------------------------------
SELECT goalid, studentid, goal_description FROM CareerGoal WHERE studentid = @studentid ORDER BY goalid;

-- ----------------------------------------------------------------------
-- GetApplicationsForStudent
-- ----------------------------------------------------------------------
SELECT a.applicationid, a.studentid, a.internshipid, a.submitted_at, a.cover_letter, a.current_status,
            i.position_title, c.company_name
            FROM Application a
            JOIN Internship i ON i.internshipid = a.internshipid
            JOIN Company c ON c.companyid = i.companyid
            WHERE a.studentid = @studentid ORDER BY a.applicationid;

-- ----------------------------------------------------------------------
-- GetApplicationStatuses
-- ----------------------------------------------------------------------
SELECT historyid, applicationid, status, date_time_stamp FROM ApplicationStatusHistory ORDER BY historyid;

-- ----------------------------------------------------------------------
-- GetNotifications
-- ----------------------------------------------------------------------
SELECT notificationid, userid, messagetext, send_date_time FROM AppNotification WHERE userid = @userid AND historyid IS NOT NULL ORDER BY send_date_time DESC, notificationid DESC;

-- ----------------------------------------------------------------------
-- GetCompanies
-- ----------------------------------------------------------------------
SELECT companyid, company_name, industry, approval_status, website FROM Company ORDER BY companyid;

-- ----------------------------------------------------------------------
-- GetCompanyReps
-- ----------------------------------------------------------------------
SELECT cr.repid, cr.companyid, cr.userid, u.name, u.email, c.company_name
            FROM CompanyRepresentative cr
            JOIN Users u ON u.userid = cr.userid
            JOIN Company c ON c.companyid = cr.companyid
            ORDER BY cr.repid;

-- ----------------------------------------------------------------------
-- UpdateCompanyProfile
-- ----------------------------------------------------------------------
UPDATE Company SET company_name = @company_name, industry = @industry, website = @website WHERE companyid = @companyid;

-- ----------------------------------------------------------------------
-- UpdateSkill
-- ----------------------------------------------------------------------
UPDATE Skill SET skill_name = @skill_name, skill_type = @skill_type WHERE skillid = @skillid;

-- ----------------------------------------------------------------------
-- UpdateCourse
-- ----------------------------------------------------------------------
UPDATE Course SET course_name = @course_name WHERE courseid = @courseid;

-- ----------------------------------------------------------------------
-- GetInternships
-- ----------------------------------------------------------------------
SELECT i.internshipid, i.position_title, i.field, i.locations, i.deadline, i.status, i.description, i.duration, c.company_name FROM Internship i JOIN Company c ON c.companyid = i.companyid WHERE 1=1 AND (i.position_title LIKE ('%' + @search + '%') OR c.company_name LIKE ('%' + @search + '%') OR i.field LIKE ('%' + @search + '%') OR i.locations LIKE ('%' + @search + '%')) ORDER BY i.internshipid;

-- ----------------------------------------------------------------------
-- GetInternshipsFiltered
-- ----------------------------------------------------------------------
SELECT i.internshipid, i.position_title, i.field, i.locations, i.deadline, i.status, i.description, i.duration, c.company_name FROM Internship i JOIN Company c ON c.companyid = i.companyid WHERE i.status = 'Open' AND i.field LIKE ('%' + @field + '%') AND i.locations LIKE ('%' + @location + '%') AND i.duration = @duration AND (i.position_title LIKE ('%' + @search + '%') OR c.company_name LIKE ('%' + @search + '%') OR i.field LIKE ('%' + @search + '%') OR i.locations LIKE ('%' + @search + '%')) ORDER BY i.internshipid;

-- ----------------------------------------------------------------------
-- GetInternshipSkills
-- ----------------------------------------------------------------------
SELECT r.internshipid, sk.skill_name FROM Requires r JOIN Skill sk ON sk.skillid = r.skillid ORDER BY r.internshipid, sk.skill_name;

-- ----------------------------------------------------------------------
-- GetApplicationsForInternship
-- ----------------------------------------------------------------------
SELECT a.applicationid, a.studentid, a.internshipid, a.submitted_at, a.cover_letter, a.current_status,
            u.name AS student_name, u.email AS student_email, s.major, s.gpa, s.study_year, s.university
            FROM Application a
            JOIN Student s ON s.studentid = a.studentid
            JOIN Users u ON u.userid = s.userid
            WHERE a.internshipid = @internshipid AND (u.name LIKE ('%' + @search + '%') OR u.email LIKE ('%' + @search + '%') OR s.major LIKE ('%' + @search + '%')) ORDER BY a.applicationid;

-- ----------------------------------------------------------------------
-- GetApplicantsPerInternship
-- ----------------------------------------------------------------------
SELECT i.internshipid, i.position_title, count(DISTINCT a.applicationid) AS applicant_count FROM Internship i LEFT JOIN Application a ON a.internshipid = i.internshipid GROUP BY i.internshipid, i.position_title ORDER BY i.internshipid;

-- ----------------------------------------------------------------------
-- GetMostRequiredSkills
-- ----------------------------------------------------------------------
SELECT sk.skill_name, count(*) AS required_by_internship_count FROM Requires r JOIN Skill sk ON sk.skillid = r.skillid GROUP BY sk.skill_name ORDER BY required_by_internship_count DESC, sk.skill_name;

-- ----------------------------------------------------------------------
-- GetUserRoleCounts
-- ----------------------------------------------------------------------
SELECT role, count(*) AS user_count FROM Users GROUP BY role ORDER BY role;

-- ----------------------------------------------------------------------
-- GetAccountStatusCounts
-- ----------------------------------------------------------------------
SELECT accountstatus, count(*) AS user_count FROM Users GROUP BY accountstatus ORDER BY accountstatus;

-- ----------------------------------------------------------------------
-- GetCompanyApprovalCounts
-- ----------------------------------------------------------------------
SELECT approval_status, count(*) AS company_count FROM Company GROUP BY approval_status ORDER BY approval_status;

-- ----------------------------------------------------------------------
-- GetCompanyIdForUser
-- ----------------------------------------------------------------------
SELECT cr.companyid FROM CompanyRepresentative cr WHERE cr.userid = @userid;

-- ----------------------------------------------------------------------
-- GetInternshipsForCompany
-- ----------------------------------------------------------------------
SELECT i.internshipid, i.position_title, i.field, i.locations, i.deadline, i.status, i.description, i.duration, c.company_name FROM Internship i JOIN Company c ON c.companyid = i.companyid WHERE i.companyid = @companyid AND (i.position_title LIKE ('%' + @search + '%') OR i.field LIKE ('%' + @search + '%') OR i.locations LIKE ('%' + @search + '%')) ORDER BY i.internshipid;

-- ----------------------------------------------------------------------
-- InsertUser
-- ----------------------------------------------------------------------
INSERT INTO Users (name, email, password, role, accountstatus) VALUES (@name, @email, @password, @role, @accountstatus); SELECT CAST(scope_identity() AS int);

-- ----------------------------------------------------------------------
-- InsertStudent
-- ----------------------------------------------------------------------
INSERT INTO Student (userid, major, gpa, study_year, university) VALUES (@userid, @major, @gpa, @study_year, @university); SELECT CAST(scope_identity() AS int);

-- ----------------------------------------------------------------------
-- InsertCompany
-- ----------------------------------------------------------------------
INSERT INTO Company (company_name, industry, approval_status, website) VALUES (@company_name, @industry, @approval_status, @website); SELECT CAST(scope_identity() AS int);

-- ----------------------------------------------------------------------
-- InsertCompanyRepresentative
-- ----------------------------------------------------------------------
INSERT INTO CompanyRepresentative (companyid, userid) VALUES (@companyid, @userid); SELECT CAST(scope_identity() AS int);

-- ----------------------------------------------------------------------
-- GetSkills
-- ----------------------------------------------------------------------
SELECT skillid, skill_name, skill_type FROM Skill ORDER BY skillid;

-- ----------------------------------------------------------------------
-- GetCourses
-- ----------------------------------------------------------------------
SELECT courseid, course_name FROM Course ORDER BY courseid;

-- ----------------------------------------------------------------------
-- GetAllNotifications
-- ----------------------------------------------------------------------
SELECT notificationid, historyid, userid, messagetext, send_date_time FROM AppNotification ORDER BY notificationid;

-- ----------------------------------------------------------------------
-- GetUserById
-- ----------------------------------------------------------------------
SELECT userid, name, email, password, role, accountstatus FROM Users WHERE userid = @userid;

-- ----------------------------------------------------------------------
-- UpdatePassword
-- ----------------------------------------------------------------------
UPDATE Users SET password = @password WHERE userid = @userid;

-- ----------------------------------------------------------------------
-- InsertApplication
-- ----------------------------------------------------------------------
SELECT COUNT(*) FROM Application WHERE studentid = @studentid AND internshipid = @internshipid;
INSERT INTO Application (studentid, internshipid, submitted_at, cover_letter, current_status) VALUES (@studentid, @internshipid, GETDATE(), @cover, 'pending'); SELECT CAST(scope_identity() AS int);

-- ----------------------------------------------------------------------
-- InsertStatusHistory
-- ----------------------------------------------------------------------
INSERT INTO ApplicationStatusHistory (applicationid, date_time_stamp, status) VALUES (@applicationid, GETDATE(), @status); SELECT CAST(scope_identity() AS int);

-- ----------------------------------------------------------------------
-- UpdateApplicationStatus
-- ----------------------------------------------------------------------
UPDATE Application SET current_status = @status WHERE applicationid = @applicationid;
INSERT INTO ApplicationStatusHistory (applicationid, date_time_stamp, status) VALUES (@applicationid, GETDATE(), @status); SELECT CAST(scope_identity() AS int);

-- ----------------------------------------------------------------------
-- InsertNotification
-- ----------------------------------------------------------------------
INSERT INTO AppNotification (historyid, userid, messagetext, send_date_time) VALUES (@historyid, @userid, @message, GETDATE());

-- ----------------------------------------------------------------------
-- GetInternshipById
-- ----------------------------------------------------------------------
SELECT i.internshipid, i.companyid, i.position_title, i.field, i.locations, i.deadline, i.status, i.description, i.duration, c.company_name FROM Internship i JOIN Company c ON c.companyid = i.companyid WHERE i.internshipid = @internshipid;

-- ----------------------------------------------------------------------
-- InsertInternship
-- ----------------------------------------------------------------------
INSERT INTO Internship (companyid, position_title, field, locations, deadline, status, description, duration) VALUES (@companyid, @position_title, @field, @locations, @deadline, @status, @description, @duration); SELECT CAST(scope_identity() AS int);

-- ----------------------------------------------------------------------
-- UpdateInternship
-- ----------------------------------------------------------------------
UPDATE Internship SET position_title = @position_title, field = @field, locations = @locations, deadline = @deadline, status = @status, description = @description, duration = @duration WHERE internshipid = @internshipid;

-- ----------------------------------------------------------------------
-- SetInternshipStatus
-- ----------------------------------------------------------------------
UPDATE Internship SET status = @status WHERE internshipid = @internshipid;

-- ----------------------------------------------------------------------
-- DeleteInternshipSkills
-- ----------------------------------------------------------------------
DELETE FROM Requires WHERE internshipid = @internshipid;

-- ----------------------------------------------------------------------
-- InsertInternshipSkill
-- ----------------------------------------------------------------------
INSERT INTO Requires (internshipid, skillid) VALUES (@internshipid, @skillid);

-- ----------------------------------------------------------------------
-- GetSkillsForInternship
-- ----------------------------------------------------------------------
SELECT sk.skillid, sk.skill_name FROM Requires r JOIN Skill sk ON sk.skillid = r.skillid WHERE r.internshipid = @internshipid ORDER BY sk.skill_name;

-- ----------------------------------------------------------------------
-- GetApplicationById
-- ----------------------------------------------------------------------
SELECT a.applicationid, a.studentid, a.internshipid, a.submitted_at, a.cover_letter, a.current_status,
            i.position_title, i.companyid, c.company_name, u.userid AS student_userid, u.name AS student_name, u.email AS student_email
            FROM Application a
            JOIN Internship i ON i.internshipid = a.internshipid
            JOIN Company c ON c.companyid = i.companyid
            JOIN Student s ON s.studentid = a.studentid
            JOIN Users u ON u.userid = s.userid
            WHERE a.applicationid = @applicationid;

-- ----------------------------------------------------------------------
-- GetStudentByStudentId
-- ----------------------------------------------------------------------
SELECT s.studentid, s.userid, s.major, s.gpa, s.study_year, s.university, u.name, u.email
            FROM Student s JOIN Users u ON u.userid = s.userid WHERE s.studentid = @studentid;

-- ----------------------------------------------------------------------
-- GetAllApplications
-- ----------------------------------------------------------------------
SELECT a.applicationid, a.studentid, a.internshipid, a.submitted_at, a.current_status,
            i.position_title, c.company_name, u.name AS student_name, u.email AS student_email
            FROM Application a
            JOIN Internship i ON i.internshipid = a.internshipid
            JOIN Company c ON c.companyid = i.companyid
            JOIN Student s ON s.studentid = a.studentid
            JOIN Users u ON u.userid = s.userid
            WHERE 1=1 AND (u.name LIKE ('%' + @search + '%') OR u.email LIKE ('%' + @search + '%') OR i.position_title LIKE ('%' + @search + '%') OR c.company_name LIKE ('%' + @search + '%') OR a.current_status LIKE ('%' + @search + '%')) ORDER BY a.applicationid;

-- ----------------------------------------------------------------------
-- UpdateCompanyApproval
-- ----------------------------------------------------------------------
UPDATE Company SET approval_status = @status WHERE companyid = @companyid;

-- ----------------------------------------------------------------------
-- UpdateAccountStatus
-- ----------------------------------------------------------------------
UPDATE Users SET accountstatus = @status WHERE userid = @userid;

-- ----------------------------------------------------------------------
-- InsertSkill
-- ----------------------------------------------------------------------
INSERT INTO Skill (skill_name, skill_type) VALUES (@skill_name, @skill_type); SELECT CAST(scope_identity() AS int);

-- ----------------------------------------------------------------------
-- DeleteSkill
-- ----------------------------------------------------------------------
DELETE FROM Requires WHERE skillid = @skillid; DELETE FROM HasSkill WHERE skillid = @skillid; DELETE FROM Skill WHERE skillid = @skillid;

-- ----------------------------------------------------------------------
-- InsertCourse
-- ----------------------------------------------------------------------
INSERT INTO Course (course_name) VALUES (@course_name); SELECT CAST(scope_identity() AS int);

-- ----------------------------------------------------------------------
-- DeleteCourse
-- ----------------------------------------------------------------------
DELETE FROM Takes WHERE courseid = @courseid; DELETE FROM Course WHERE courseid = @courseid;

-- ----------------------------------------------------------------------
-- UpdateStudentProfile
-- ----------------------------------------------------------------------
UPDATE Student SET major = @major, gpa = @gpa, study_year = @study_year, university = @university WHERE studentid = @studentid;

-- ----------------------------------------------------------------------
-- AddStudentSkill
-- ----------------------------------------------------------------------
SELECT COUNT(*) AS c FROM HasSkill WHERE studentid = @studentid AND skillid = @skillid;
INSERT INTO HasSkill (studentid, skillid, SkillProficiency) VALUES (@studentid, @skillid, @proficiency);

-- ----------------------------------------------------------------------
-- AddStudentCourse
-- ----------------------------------------------------------------------
SELECT COUNT(*) AS c FROM Takes WHERE studentid = @studentid AND courseid = @courseid;
INSERT INTO Takes (studentid, courseid, status) VALUES (@studentid, @courseid, @status);

-- ----------------------------------------------------------------------
-- AddProject
-- ----------------------------------------------------------------------
INSERT INTO Project (studentid, project_title) VALUES (@studentid, @project_title); SELECT CAST(scope_identity() AS int);

-- ----------------------------------------------------------------------
-- AddCareerGoal
-- ----------------------------------------------------------------------
INSERT INTO CareerGoal (studentid, goal_description) VALUES (@studentid, @goal_description); SELECT CAST(scope_identity() AS int);

-- ----------------------------------------------------------------------
-- GetBroadcastNotifications
-- ----------------------------------------------------------------------
SELECT n.notificationid, n.userid, n.messagetext, n.send_date_time, u.role FROM AppNotification n JOIN Users u ON u.userid = n.userid WHERE n.historyid IS NULL ORDER BY n.send_date_time DESC, n.notificationid DESC;

-- ----------------------------------------------------------------------
-- GetBroadcastRecipientIds
-- ----------------------------------------------------------------------
SELECT userid FROM Users WHERE role = 'Student' ORDER BY userid;
SELECT userid FROM Users WHERE role = 'CompanyRep' ORDER BY userid;
SELECT userid FROM Users WHERE role IN ('Student', 'CompanyRep') ORDER BY userid;

-- ----------------------------------------------------------------------
-- InsertBroadcastNotification
-- ----------------------------------------------------------------------
INSERT INTO AppNotification (historyid, userid, messagetext, send_date_time) VALUES (NULL, @userid, @message, @send_date_time);

-- ----------------------------------------------------------------------
-- DeleteBroadcastGroup
-- ----------------------------------------------------------------------
DELETE FROM AppNotification WHERE historyid IS NULL AND messagetext = @message AND send_date_time = @send_date_time;

--///////////////////////////////////////////////////////////////////////////
-- TOTAL: 65 data-access methods, 86 SQL statements
--///////////////////////////////////////////////////////////////////////////
