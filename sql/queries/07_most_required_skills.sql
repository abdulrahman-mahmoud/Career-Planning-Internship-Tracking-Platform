USE CareerPath;

-- Report: skills most required by internships
SELECT
    sk.skill_name,
    count(*) AS required_by_internship_count
FROM Requires r
JOIN Skill sk ON sk.skillid = r.skillid
GROUP BY sk.skill_name
ORDER BY required_by_internship_count DESC, sk.skill_name;
