USE CareerPath;

-- Applications: current status, status history, and notifications

-- 1. Applications with current status
SELECT
    a.applicationid,
    a.studentid,
    a.internshipid,
    a.submitted_at,
    a.current_status
FROM Application a
ORDER BY a.applicationid;

-- 2. Status history for each application
SELECT
    h.historyid,
    h.applicationid,
    h.status,
    h.date_time_stamp
FROM ApplicationStatusHistory h
ORDER BY h.historyid;

-- 3. Notifications
SELECT
    n.notificationid,
    n.historyid,
    n.userid,
    n.messagetext,
    n.send_date_time
FROM AppNotification n
ORDER BY n.notificationid;
