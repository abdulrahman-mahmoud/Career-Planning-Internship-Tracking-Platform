USE CareerPath;

-- Account queries: roles, account status, admin/rep links
-- 1. All user accounts
SELECT
    userid,
    name,
    email,
    role,
    accountstatus
FROM Users
ORDER BY userid;

-- 2. Administrator records with the linked user
SELECT
    a.adminid,
    a.userid,
    u.name,
    u.email
FROM Administrator a
JOIN Users u ON u.userid = a.userid
ORDER BY a.adminid;

-- 3. Company representative records with the linked user
SELECT
    cr.repid,
    cr.companyid,
    cr.userid,
    u.name,
    u.email
FROM CompanyRepresentative cr
JOIN Users u ON u.userid = cr.userid
ORDER BY cr.repid;
