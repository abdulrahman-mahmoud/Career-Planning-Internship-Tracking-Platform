USE CareerPath;

-- Student profile: education, skills with proficiency, courses, projects, career goals

-- 1. Student records with the linked user account
SELECT
    s.studentid,
    s.major,
    s.gpa,
    s.study_year,
    s.university,
    u.name AS user_name
FROM Student s
JOIN Users u ON u.userid = s.userid
ORDER BY s.studentid;

-- 2. Student skills with proficiency
SELECT
    sh.studentid,
    sk.skill_name,
    sh.SkillProficiency
FROM HasSkill sh
JOIN Skill sk ON sk.skillid = sh.skillid
ORDER BY sh.studentid, sk.skill_name;

-- 3. Courses taken by students with status
SELECT
    t.studentid,
    c.course_name,
    t.status
FROM Takes t
JOIN Course c ON c.courseid = t.courseid
ORDER BY t.studentid, c.course_name;

-- 4. Student projects
SELECT
    p.projectid,
    p.project_title,
    p.studentid
FROM Project p
ORDER BY p.projectid;

-- 5. Student career goals
SELECT
    cg.goalid,
    cg.goal_description,
    cg.studentid
FROM CareerGoal cg
ORDER BY cg.goalid;
