-- CareerPath database: this script creates the schema and sample data in the CareerPath database.
USE CareerPath;

-- Users entity
create table Users (
	userid int identity(1, 1) primary key,
	name varchar(50) not null,
	email varchar(255) unique not null,
	password varchar(255) not null, -- varchar(255) because passwords will be stored as hashes
	role varchar(50),
	accountstatus varchar(50)
);

-- Adminstrator entity
create table Adminstrator (
	adminid int identity(1, 1) primary key,
	userid int,
	
	foreign key (userid) references Users(userid)
);

-- Company entity
create table Company (
	companyid int identity(1,1) primary key,
	company_name varchar(50) not null unique,
	industry varchar(100) not null,
	approval_status varchar(20) not null default 'Pending',
	website varchar(255)
);

-- Company Representative entity
create table CompanyRepresentative (
	repid int identity(1, 1) primary key,
	
	companyid int,
	foreign key (companyid) references Company(companyid),

	userid int,
	foreign key (userid) references Users(userid)
);

-- Student entity
create table Student (
	studentid int identity(1, 1) primary key,

	userid int,
	foreign key (userid) references Users(userid),

	major varchar(75),
	gpa decimal(3, 2) check (gpa >= 0.00 and gpa <= 4.00),
	study_year int check (study_year between 1 and 5),
	university varchar(75)
);

-- Career Goal entity
create table CareerGoal (
	goalid int identity(1, 1) primary key,

	studentid int,
	foreign key (studentid) references Student(studentid),

	goal_description varchar(1000)
);

-- Internship entity
create table Internship (
	internshipid int identity(1, 1) primary key,

	companyid int not null,
	foreign key (companyid) references Company(companyid),

	position_title varchar(75) not null,
	field varchar(75),
	locations varchar(100),
	deadline date not null,
	status varchar(20) not null,
	description varchar(1000),
	duration int not null
);

-- Application entity
create table Application (
	applicationid int identity(1, 1) primary key,

	studentid int not null,
	foreign key (studentid) references Student(studentid),

	internshipid int not null,
	foreign key (internshipid) references Internship(internshipid),

	submitted_at datetime2 not null default getdate(),
	cover_letter varchar(1000),
	current_status varchar(20) not null default 'pending'

	unique (studentid, internshipid) -- means the same student cant apply for the same internship twice
);

-- Course entity
create table Course (
	courseid int identity(1, 1) primary key,
	course_name varchar(100)
);

-- Project entity
create table Project (
	projectid int identity(1, 1) primary key,
	
	studentid int not null,
	foreign key (studentid) references Student(studentid),

	project_title varchar(100)
);

-- Skill entity
create table Skill (
	skillid int identity(1, 1) primary key,
	skill_name varchar(100) not null,
	skill_type varchar(20) not null
);

-- Application Status History entity
create table ApplicationStatusHistory (
	historyid int identity(1, 1) primary key,

	applicationid int not null,
	foreign key (applicationid) references Application(applicationid),

	date_time_stamp datetime2 not null default getdate(),
	status varchar(20) not null
);

-- Notification entity
create table AppNotification (
	notificationid int identity(1, 1) primary key,

	historyid int not null,
	foreign key (historyid) references ApplicationStatusHistory(historyid),

	userid int not null,
	foreign key (userid) references Users(userid),

	messagetext varchar(1000) not null,
	send_date_time datetime2 not null default getdate()
);

--///////////////////////////////////////////////////////////////////////////
-- RELATIONSHIPS CREATION

-- HasSkill relationship between Student and Skill
create table HasSkill (
	studentid int not null,
	foreign key (studentid) references Student(studentid),

	skillid int not null,
	foreign key (skillid) references Skill(skillid),

	primary key(studentid, skillid),
	SkillProficiency varchar(100) not null default 'Beginner'
);

-- Takes relationship between Course and Student
create table Takes (
	studentid int not null,
	foreign key (studentid) references Student(studentid),

	courseid int not null,
	foreign key (courseid) references Course(courseid),

	primary key (studentid, courseid),
	status varchar(20) not null default 'In Progress'
);

-- Demonstrates relationship between Project and Skill
create table Demonstrates (
	projectid int,
	foreign key (projectid) references Project(projectid),

	skillid int,
	foreign key (skillid) references Skill(skillid),

    primary key (projectid, skillid)
);

-- Requires relationship between Internship and Skill
create table Requires (
	internshipid int not null,
	foreign key (internshipid) references Internship(internshipid),

	skillid int not null,
	foreign key (skillid) references Skill(skillid),

	primary key (internshipid, skillid)
);


--/////////////////////////////////////////////////////////////
-- ENTITY SAMPLE DATA

-- 1. Users (IDs 1 to 6)
insert into Users (name, email, password, role, accountstatus)
values
	('Hassan Ali', 'hassan@admin.com', 'pass123', 'Admin', 'Active'),
	('Karim Nabil', 'karim@microsoft.com', 'pass123', 'CompanyRep', 'Active'),
	('Mona Tarek', 'mona@vodafone.com', 'pass123', 'CompanyRep', 'Active'),
	('Omar Khaled', 'omar@student.edu', 'pass123', 'Student', 'Active'),
	('Salma Adel', 'salma@student.edu', 'pass123', 'Student', 'Active'),
	('Youssef Samir', 'youssef@student.edu', 'pass123', 'Student', 'Active');

-- 2. Adminstrator (links to userid = 1)
insert into Adminstrator (userid)
values
	(1);

-- 3. Company (IDs 1 to 3)
insert into Company (company_name, industry, approval_status, website)
values
	('Microsoft Egypt', 'Software & Cloud', 'Approved', 'https://microsoft.com'),
	('Vodafone Intelligent Solutions', 'Telecom & Tech', 'Approved', 'https://vodafone.com'),
	('StartupX', 'FinTech', 'Pending', 'https://startupx.io');

-- 4. CompanyRepresentative (links companyid to userid)
insert into CompanyRepresentative (companyid, userid)
values
	(1, 2),
	(2, 3);

-- 5. Student (IDs 1 to 3, links to userids 4, 5, 6)
insert into Student (userid, major, gpa, study_year, university)
values
	(4, 'Computer Science', 3.75, 3, 'Cairo University'),
	(5, 'Software Engineering', 3.90, 4, 'German University in Cairo'),
	(6, 'Data Science', 3.20, 2, 'American University in Cairo');

-- 6. CareerGoal
insert into CareerGoal (studentid, goal_description)
values
	(1, 'Become a Backend Software Engineer specializing in C# and cloud systems.'),
	(2, 'Work as a Full-Stack Developer at a global tech company.'),
	(3, 'Build machine learning models for financial analytics.');

-- 7. Internship (IDs 1 to 3)
insert into Internship (companyid, position_title, field, locations, deadline, status, description, duration)
values
	(1, 'Software Engineering Intern', 'Software Development', 'Cairo', '2026-12-30', 'Open', 'Work on backend web APIs using C# and ASP.NET Core.', 12),
	(2, 'Data Analyst Intern', 'Data Science', 'Smart Village, Giza', '2026-12-25', 'Open', 'Analyze customer data and build SQL dashboards.', 8),
	(1, 'Cloud Infrastructure Intern', 'Cloud Computing', 'Remote', '2026-12-20', 'Closed', 'Assist with Azure deployments and monitoring.', 10);

-- 8. Application (IDs 1 to 3)
insert into Application (studentid, internshipid, cover_letter, current_status)
values
	(1, 1, 'I have strong experience in C#, SQL Server, and building web apps.', 'Under Review'),
	(2, 1, 'Passionate about full-stack engineering with a 3.90 GPA.', 'Accepted'),
	(3, 2, 'Experienced in Python, SQL, and statistical modeling.', 'pending');

-- 9. Course (IDs 1 to 4)
insert into Course (course_name)
values
	('Database Management Systems'),
	('Web Application Development'),
	('Data Structures and Algorithms'),
	('Machine Learning Fundamentals');

-- 10. Project (IDs 1 to 3)
insert into Project (studentid, project_title)
values
	(1, 'Career Planning & Internship Tracking Platform'),
	(2, 'E-Commerce REST API'),
	(3, 'Stock Price Predictor');

-- 11. Skill (IDs 1 to 5)
insert into Skill (skill_name, skill_type)
values
	('C#', 'Programming'),
	('SQL Server', 'Database'),
	('ASP.NET Core', 'Framework'),
	('Python', 'Programming'),
	('Git', 'Tool');

-- 12. ApplicationStatusHistory (IDs 1 to 4)
insert into ApplicationStatusHistory (applicationid, status)
values
	(1, 'pending'),
	(1, 'Under Review'),
	(2, 'pending'),
	(2, 'Accepted');

-- 13. AppNotification
insert into AppNotification (historyid, userid, messagetext)
values
	(2, 4, 'Your application for Software Engineering Intern at Microsoft Egypt is now Under Review.'),
	(4, 5, 'Congratulations! Your application for Software Engineering Intern at Microsoft Egypt was Accepted.');

-- ///////////////////////////////////////////////////////////////////////////
-- M:N RELATIONSHIPS SAMPLE DATA

-- HasSkill (Student <-> Skill)
insert into HasSkill (studentid, skillid, SkillProficiency)
values
	(1, 1, 'Intermediate'),
	(1, 2, 'Advanced'),
	(1, 3, 'Beginner'),
	(2, 1, 'Advanced'),
	(2, 3, 'Intermediate'),
	(3, 4, 'Advanced'),
	(3, 2, 'Intermediate');

-- Takes (Student <-> Course)
insert into Takes (studentid, courseid, status)
values
	(1, 1, 'Completed'),
	(1, 2, 'In Progress'),
	(2, 1, 'Completed'),
	(2, 3, 'Completed'),
	(3, 4, 'In Progress');

-- Demonstrates (Project <-> Skill)
insert into Demonstrates (projectid, skillid)
values
	(1, 1),
	(1, 2),
	(1, 3),
	(2, 1),
	(3, 4);

-- Requires (Internship <-> Skill)
insert into Requires (internshipid, skillid)
values
	(1, 1),
	(1, 2),
	(1, 3),
	(2, 2),
	(2, 4),
	(3, 5);
