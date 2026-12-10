--///////////////////////////////////////////////////////////////////////////
-- CAREERPATH - APPLICATION QUERIES
-- run after 01_CreateTables.sql and 02_InsertData.sql
-- every query below is used by one of the application screens
--///////////////////////////////////////////////////////////////////////////

use CareerPath;
go

-- 1. list all students with their account information
select u.userid, u.name, u.email, s.major, s.gpa, s.study_year, s.university
from Users u
inner join Student s on s.userid = u.userid
order by s.gpa desc;

-- 2. search open internships by field and location (directory filters)
select i.internshipid, i.position_title, c.company_name, i.locations, i.duration, i.deadline
from Internship i
inner join Company c on c.companyid = i.companyid
where i.status = 'Open'
	and i.field = 'Software Development'
	and i.locations like '%Cairo%'
order by i.deadline;

-- 3. open internships lasting between 3 and 6 months
select i.internshipid, i.position_title, c.company_name, i.duration, i.deadline
from Internship i
inner join Company c on c.companyid = i.companyid
where i.status = 'Open'
	and i.duration between 3 and 6
order by i.duration, i.deadline;

-- 4. every application with its student, internship and company
select a.applicationid, u.name as student_name, i.position_title, c.company_name,
	a.current_status, a.submitted_at
from Application a
inner join Student s on s.studentid = a.studentid
inner join Users u on u.userid = s.userid
inner join Internship i on i.internshipid = a.internshipid
inner join Company c on c.companyid = i.companyid
order by a.submitted_at desc;

-- 5. status history of one application (application page timeline)
select h.date_time_stamp, h.status
from ApplicationStatusHistory h
where h.applicationid = 1
order by h.date_time_stamp;

-- 6. how many applications exist per status
select current_status, count(*) as applications
from Application
group by current_status
having count(*) > 5
order by applications desc;

-- 7. number of applications per internship, busiest first
select i.internshipid, i.position_title, c.company_name, count(a.applicationid) as total_applications
from Internship i
inner join Company c on c.companyid = i.companyid
left join Application a on a.internshipid = i.internshipid
group by i.internshipid, i.position_title, c.company_name
order by total_applications desc;

-- 8. internships that have not received any application yet
select i.internshipid, i.position_title, c.company_name, i.deadline
from Internship i
inner join Company c on c.companyid = i.companyid
where not exists (
	select 1
	from Application a
	where a.internshipid = i.internshipid
)
order by i.deadline;

-- 9. students who have never applied for an internship
select u.name, s.major, s.university
from Student s
inner join Users u on u.userid = s.userid
where not exists (
	select 1
	from Application a
	where a.studentid = s.studentid
)
order by u.name;

-- 10. companies that have not published any internship
select c.companyid, c.company_name, c.industry
from Company c
where not exists (
	select 1
	from Internship i
	where i.companyid = c.companyid
)
order by c.company_name;

-- 11. companies waiting for administrator approval
select companyid, company_name, industry, website
from Company
where approval_status = 'Pending'
order by company_name;

-- 12. average, minimum and maximum GPA per university
select university, count(*) as students, avg(gpa) as average_gpa,
	min(gpa) as min_gpa, max(gpa) as max_gpa
from Student
group by university
order by average_gpa desc;

-- 13. students whose GPA is above the overall average
select u.name, s.university, s.gpa
from Student s
inner join Users u on u.userid = s.userid
where s.gpa > (
	select avg(gpa)
	from Student
)
order by s.gpa desc;

-- 14. the ten most requested skills in internship postings (M:N)
select top 10 s.skill_name, s.skill_type, count(r.internshipid) as internships
from Skill s
inner join Requires r on r.skillid = s.skillid
group by s.skill_name, s.skill_type
order by internships desc, s.skill_name;

-- 15. students who have the SQL skill (M:N, profile page)
select u.name, st.university, hs.SkillProficiency
from HasSkill hs
inner join Skill s on s.skillid = hs.skillid
inner join Student st on st.studentid = hs.studentid
inner join Users u on u.userid = st.userid
where s.skill_name = 'SQL'
order by u.name;

-- 16. how many students list each skill
select s.skill_name, count(*) as students
from Skill s
inner join HasSkill hs on hs.skillid = s.skillid
group by s.skill_name
having count(*) >= 2
order by students desc, s.skill_name;

-- 17. the most taken courses (M:N)
select c.course_name, count(*) as students
from Course c
inner join Takes t on t.courseid = c.courseid
group by c.course_name
order by students desc, c.course_name;

-- 18. courses taken by students and the status of each course
select u.name, c.course_name, t.status
from Takes t
inner join Course c on c.courseid = t.courseid
inner join Student st on st.studentid = t.studentid
inner join Users u on u.userid = st.userid
order by c.course_name, u.name;

-- 19. projects and the skills each project demonstrates (M:N)
select u.name as student_name, p.project_title, s.skill_name
from Project p
inner join Student st on st.studentid = p.studentid
inner join Users u on u.userid = st.userid
inner join Demonstrates d on d.projectid = p.projectid
inner join Skill s on s.skillid = d.skillid
order by p.project_title, s.skill_name;

-- 20. internships that require a specific skill
select i.internshipid, i.position_title, c.company_name
from Internship i
inner join Company c on c.companyid = i.companyid
where exists (
	select 1
	from Requires r
	inner join Skill s on s.skillid = r.skillid
	where r.internshipid = i.internshipid
		and s.skill_name = 'C#'
)
order by i.position_title;

-- 21. skill match percentage between student 2 and every open internship
select i.internshipid, i.position_title, c.company_name,
	count(r.skillid) as required_skills,
	count(hs.skillid) as matched_skills,
	cast(100.0 * count(hs.skillid) / nullif(count(r.skillid), 0) as decimal(5, 2)) as match_percent
from Internship i
inner join Company c on c.companyid = i.companyid
inner join Requires r on r.internshipid = i.internshipid
left join HasSkill hs on hs.skillid = r.skillid and hs.studentid = 2
where i.status = 'Open'
group by i.internshipid, i.position_title, c.company_name
order by match_percent desc, i.position_title;

-- 22. number of applications received per month
select year(submitted_at) as application_year, month(submitted_at) as application_month,
	count(*) as applications
from Application
group by year(submitted_at), month(submitted_at)
order by application_year, application_month;

-- 23. accepted applications per company
select c.company_name, count(*) as accepted_applications
from Application a
inner join Internship i on i.internshipid = a.internshipid
inner join Company c on c.companyid = i.companyid
where a.current_status = 'Accepted'
group by c.company_name
order by accepted_applications desc, c.company_name;

-- 24. approved companies ranked by applications and accepted applicants
select c.company_name, count(a.applicationid) as total_applications,
	sum(case when a.current_status = 'Accepted' then 1 else 0 end) as accepted_applications
from Company c
inner join Internship i on i.companyid = c.companyid
left join Application a on a.internshipid = i.internshipid
where c.approval_status = 'Approved'
group by c.company_name
order by total_applications desc, c.company_name;

-- 25. latest status of every application (subquery)
select a.applicationid, u.name as student_name, i.position_title,
	(
		select top 1 h.status
		from ApplicationStatusHistory h
		where h.applicationid = a.applicationid
		order by h.date_time_stamp desc, h.historyid desc
	) as latest_status
from Application a
inner join Student s on s.studentid = a.studentid
inner join Users u on u.userid = s.userid
inner join Internship i on i.internshipid = a.internshipid
order by a.applicationid;

-- 26. applications that were withdrawn after moving to "Under Review"
select a.applicationid, u.name as student_name, i.position_title
from Application a
inner join Student s on s.studentid = a.studentid
inner join Users u on u.userid = s.userid
inner join Internship i on i.internshipid = a.internshipid
where a.current_status = 'Withdrawn'
	and exists (
		select 1
		from ApplicationStatusHistory h
		where h.applicationid = a.applicationid
			and h.status = 'Under Review'
	)
order by a.applicationid;

-- 27. notifications received by students, newest first
select n.notificationid, u.name as student_name, n.messagetext, n.send_date_time
from AppNotification n
inner join Users u on u.userid = n.userid
order by n.send_date_time desc;

-- 28. students who applied to more than one internship
select u.name, count(*) as applications
from Application a
inner join Student s on s.studentid = a.studentid
inner join Users u on u.userid = s.userid
group by u.userid, u.name
having count(*) > 1
order by applications desc, u.name;

-- 29. internships that close within the next 30 days
select i.internshipid, i.position_title, c.company_name, i.deadline
from Internship i
inner join Company c on c.companyid = i.companyid
where i.status = 'Open'
	and i.deadline < dateadd(day, 30, cast(getdate() as date))
order by i.deadline;

-- 30. users grouped by role and account status
select role, accountstatus, count(*) as accounts
from Users
group by role, accountstatus
order by role, accountstatus;

-- 31. total applications and acceptance rate of the platform
select count(*) as total_applications,
	sum(case when current_status = 'Accepted' then 1 else 0 end) as accepted_applications,
	cast(100.0 * sum(case when current_status = 'Accepted' then 1 else 0 end) / count(*) as decimal(5, 2)) as acceptance_rate
from Application;

-- 32. lowest, highest and average GPA in the system
select min(gpa) as lowest_gpa, max(gpa) as highest_gpa, avg(gpa) as average_gpa
from Student;

-- 33. internships and average duration per field
select field, count(*) as internships, avg(duration * 1.0) as average_duration_months
from Internship
group by field
order by internships desc, field;

-- 34. number of skills and courses each student has
select u.name, count(distinct hs.skillid) as skills, count(distinct t.courseid) as courses
from Student s
inner join Users u on u.userid = s.userid
left join HasSkill hs on hs.studentid = s.studentid
left join Takes t on t.studentid = s.studentid
group by u.userid, u.name
order by skills desc, courses desc, u.name;

-- 35. skills that student 1 shares with open internships
select u.name, s.skill_name, i.position_title, i.field
from Student st
inner join Users u on u.userid = st.userid
inner join HasSkill h on h.studentid = st.studentid
inner join Skill s on s.skillid = h.skillid
inner join Requires r on r.skillid = s.skillid
inner join Internship i on i.internshipid = r.internshipid
where i.status = 'Open'
	and st.studentid = 1
order by i.position_title, s.skill_name;
