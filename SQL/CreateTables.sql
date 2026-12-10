--///////////////////////////////////////////////////////////////////////////
-- CAREERPATH - TABLE CREATION
-- database schema taken from notes.sql, same tables, columns, constraints
-- and relationship order
-- safe to re-run: existing tables are dropped (in FK-safe order) and recreated
--///////////////////////////////////////////////////////////////////////////

-- create the database
if db_id('CareerPath') is null
	create database CareerPath;
go

use CareerPath;
go

-- drop existing tables first so the script is idempotent (children before parents)
drop table if exists Requires;
drop table if exists Demonstrates;
drop table if exists Takes;
drop table if exists HasSkill;
drop table if exists AppNotification;
drop table if exists ApplicationStatusHistory;
drop table if exists Application;
drop table if exists Project;
drop table if exists CareerGoal;
drop table if exists Internship;
drop table if exists Course;
drop table if exists Skill;
drop table if exists CompanyRepresentative;
drop table if exists Student;
drop table if exists Administrator;
drop table if exists Company;
drop table if exists Users;
go

-- Users entity
create table Users (
	userid int identity(1, 1) primary key,
	name varchar(50) not null,
	email varchar(255) unique not null,
	password varchar(255) not null, -- varchar(255) because passwords will be stored as hashes
	role varchar(50) check (role in ('Admin', 'CompanyRep', 'Student')),
	accountstatus varchar(50) check (accountstatus in ('Active', 'Suspended', 'Pending'))
);

-- Administrator entity
create table Administrator (
	adminid int identity(1, 1) primary key,
	userid int,
	
	foreign key (userid) references Users(userid)
);

-- Company entity
create table Company (
	companyid int identity(1,1) primary key,
	company_name varchar(50) not null unique,
	industry varchar(100) not null,
	approval_status varchar(20) not null default 'Pending' check (approval_status in ('Approved', 'Rejected', 'Pending')),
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
	status varchar(20) not null check (status in ('Open', 'Closed')),
	description varchar(1000),
	duration int not null check (duration > 0)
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
	current_status varchar(20) not null default 'pending' check (current_status in ('pending', 'Under Review', 'Accepted', 'Rejected', 'Withdrawn')),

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
	status varchar(20) not null check (status in ('pending', 'Under Review', 'Accepted', 'Rejected', 'Withdrawn'))
);

-- Notification entity
create table AppNotification (
	notificationid int identity(1, 1) primary key,

	historyid int, -- nullable: null for admin broadcast announcements (no status-history row)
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
