USE CareerPath;

-- Match each student's skills to internships that require the same skill
SELECT DISTINCT
    sh.studentid,
    sk.skill_name,
    i.internshipid,
    i.position_title
FROM HasSkill sh
JOIN Skill sk ON sk.skillid = sh.skillid
JOIN Requires r ON r.skillid = sh.skillid
JOIN Internship i ON i.internshipid = r.internshipid
ORDER BY sh.studentid, i.internshipid;
