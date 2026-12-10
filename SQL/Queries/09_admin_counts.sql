USE CareerPath;

-- Admin overview counts

-- User counts by role
SELECT
    role,
    count(*) AS user_count
FROM Users
GROUP BY role
ORDER BY role;

-- User counts by account status
SELECT
    accountstatus,
    count(*) AS user_count
FROM Users
GROUP BY accountstatus
ORDER BY accountstatus;

-- Company counts by approval status
SELECT
    approval_status,
    count(*) AS company_count
FROM Company
GROUP BY approval_status
ORDER BY approval_status;
