USE CareerPath;

-- Company profile: company records with approval status, and representatives

-- 1. Company records with approval status
SELECT
    c.companyid,
    c.company_name,
    c.industry,
    c.approval_status,
    c.website
FROM Company c
ORDER BY c.companyid;

-- 2. Company representatives with the linked user
SELECT
    cr.repid,
    cr.companyid,
    cr.userid,
    u.name,
    u.email
FROM CompanyRepresentative cr
JOIN Users u ON u.userid = cr.userid
ORDER BY cr.repid;
