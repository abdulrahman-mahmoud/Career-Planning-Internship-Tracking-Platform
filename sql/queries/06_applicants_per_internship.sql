USE CareerPath;

-- Report: number of applicants per internship
SELECT
    i.internshipid,
    i.position_title,
    count(DISTINCT a.applicationid) AS applicant_count
FROM Internship i
LEFT JOIN Application a ON a.internshipid = i.internshipid
GROUP BY i.internshipid, i.position_title
ORDER BY i.internshipid;
