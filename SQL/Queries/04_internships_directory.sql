USE CareerPath;

-- Internship directory: postings with company name, and required skills

-- 1. Internship postings with company name
SELECT
    i.internshipid,
    i.position_title,
    i.field,
    i.locations,
    i.deadline,
    i.status,
    i.duration,
    c.company_name
FROM Internship i
JOIN Company c ON c.companyid = i.companyid
ORDER BY i.internshipid;

-- 2. Skills required by each internship
SELECT
    r.internshipid,
    sk.skill_name
FROM Requires r
JOIN Skill sk ON sk.skillid = r.skillid
ORDER BY r.internshipid, sk.skill_name;
