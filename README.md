# RaceDay — Event Management System

## 1. Project Overview

RaceDay is an ASP.NET Core event management application that allows Organisers to create and manage racing events and Participants to register for events and view their results.

The project includes a REST API, an MVC web application, automated tests, SQL Server database integration, and Docker support.

## 2. Technologies Used

- C# and ASP.NET Core
- ASP.NET Core Web API
- ASP.NET Core MVC
- Entity Framework Core
- Microsoft SQL Server
- Docker
- Git and GitHub
- Visual Studio
- Postman
- Azure Blob Storage / Azurite for event images

## 3. Project Structure

```text
RaceDay/
├── RaceDay.API/
│   ├── Controllers/
│   ├── Models/
│   ├── Data/
│   ├── Migrations/
│   └── Dockerfile
├── RaceDay.MVC/
│   ├── Controllers/
│   ├── Models/
│   ├── Views/
│   └── Dockerfile
├── RaceDay.Tests/
├── README.md
└── RaceDay.slnx
```

The project contains three main applications:

**RaceDay.API:** Handles authentication, events, categories, enrolments, results, and database operations.

**RaceDay.MVC:** Provides the web interface used by Organisers and Participants.

**RaceDay.Tests:** Contains automated tests for API functionality.

## 4. Main Features

### Organiser Features

- Register and log in as an Organiser.
- Create racing events.
- View existing events.
- Edit event information.
- Delete events where permitted.
- Create, edit, and delete race categories.
- View registered Participants.
- Record Participant finishing times.
- Record finishing positions.
- View saved race results.

### Participant Features

- Register and log in as a Participant.
- Browse available racing events.
- View event details.
- Select a race category.
- Enrol in an event.
- View personal enrolments.
- View finishing times and race positions.
- View and edit personal profile information.

### Security and Validation

- Role-based authentication and authorisation.
- Password hashing.
- Duplicate email validation.
- Duplicate enrolment prevention.
- Validation of required event information.
- Restrictions on Organiser-only operations.

## 5. Database Design

RaceDay uses SQL Server with Entity Framework Core.

The main database tables are:

| Table | Purpose |
|---|---|
| Users | Stores Organiser and Participant accounts |
| Events | Stores racing event information |
| Categories | Stores event race categories |
| Enrolments | Records Participant event registrations |
| Results | Stores finishing times and positions |

Entity Framework Core migrations are used to create and update the database structure.

## 6. Installation and Setup

### Requirements

Install the following software:

- Visual Studio with ASP.NET and web development support.
- .NET SDK matching the project configuration.
- SQL Server or a compatible Docker SQL Server container.
- Docker Desktop for container-based execution.
- Git for cloning the repository.

### Clone the Repository

```bash
git clone -b assignment-work https://github.com/Samkelo19/RaceDay.git
cd RaceDay
```

Open `RaceDay.slnx` in Visual Studio.

### Configure the Database

Set the SQL Server connection string in the API configuration or through environment variables.

Do not store real database passwords in GitHub.

Use Entity Framework Core migrations to create the database:

```powershell
Update-Database -Project RaceDay.API -StartupProject RaceDay.API
```

Ensure that the configured SQL Server is running before applying migrations.

### Run the Application

1. Start the SQL Server database.
2. Start `RaceDay.API`.
3. Start `RaceDay.MVC`.
4. Open the MVC application in your browser.
5. Register an Organiser or Participant account.

For Docker testing, the following addresses were used:

- MVC website: `http://localhost:8090`
- REST API: `http://localhost:8091`

These Docker addresses require the containers to be running with the appropriate port mappings and environment configuration.

## 7. How to Use the System

### Organiser

1. Register an Organiser account.
2. Log in.
3. Open the Organiser Dashboard.
4. Create a racing event.
5. Create race categories for the event.
6. View Participants who enrol.
7. Record their finishing times and positions.

### Participant

1. Register a Participant account.
2. Log in.
3. Open the Participant Dashboard.
4. Browse available events.
5. Choose an event and race category.
6. Confirm enrolment.
7. View the enrolment under My Enrolments.
8. View race results when recorded by an Organiser.
9. View or update personal profile information.

## 8. Docker Integration and Testing

The application was tested using separate Docker containers for SQL Server, the API and the MVC application.

The following features were successfully tested through the Docker-hosted website:

| Test | Result |
|---|---|
| Organiser registration | Passed |
| Organiser login | Passed |
| Create event | Passed |
| Edit event | Passed |
| Delete event | Passed |
| Create race category | Passed |
| Edit race category | Passed |
| Delete race category | Passed |
| Participant registration | Passed |
| Participant login | Passed |
| View available events | Passed |
| Participant enrolment | Passed |
| View personal enrolments | Passed |
| Organiser views enrolments | Passed |
| Record race result | Passed |
| Participant views race result | Passed |
| View Participant profile | Passed |
| Edit Participant profile | Passed |
| Visual Studio solution build | Passed |

These results demonstrate that the main application workflow was functional in the tested Docker environment.

## 9. Screenshots and Evidence

The screenshots below document the application's functionality and deployment testing.

### 9.1 Organiser Event Enrolments

Shows the Organiser viewing an event's registered Participants, including enrolment ID, Participant ID, race category and enrolment date.

### 9.2 Organiser Race Results

Shows the Organiser selecting an event to manage race results.

### 9.3 Record a Race Result

Shows the form for selecting a registered Participant and entering their finishing time and position.

### 9.4 Successful Race Result

Shows the confirmation message after recording a result, together with the saved finishing time and position.

### 9.5 Participant Race Results

Shows the Participant viewing the result recorded by the Organiser.

### 9.6 Participant Profile

Shows the Participant's account details and the option to edit profile information.

### 9.7 Git Commit History

Shows the project's Git history and the final Docker integration commit.

### 9.8 GitHub Repository

Shows the completed project on the `assignment-work` branch, including the API, MVC and Tests projects.

### 9.9 Docker and Database Testing

Additional screenshots document the Docker configuration, SQL Server database setup, container execution, migrations and application testing.

**Note:** To make these screenshots appear inside the GitHub README, save them in a repository folder such as `screenshots/` and reference each file using Markdown image syntax.

## 10. Testing Summary

The RaceDay application was tested using the following methods:

- Manual MVC browser testing.
- REST API endpoint testing.
- Automated unit tests developed for API controllers.
- SQL Server database verification.
- Docker container testing.
- Git and GitHub version-control verification.

The Visual Studio solution built successfully during final testing.

The Docker-hosted application successfully completed the main workflow from event creation through Participant enrolment and race result viewing.

## 11. Current Project Status

The main RaceDay functionality has been implemented and manually tested.

Completed areas include:

- REST API development.
- MVC web interface.
- Organiser and Participant authentication.
- Event management.
- Race category management.
- Participant enrolment.
- Race result management.
- Participant profile management.
- SQL Server integration.
- Docker integration.
- GitHub source control.

## 12. Future Improvements

Possible future enhancements include:

- Email notifications for event registrations.
- Automated race result notifications.
- Improved reporting and statistics.
- Online event payment integration.
- Additional race filtering and searching.
- Cloud deployment.
- Improved mobile responsiveness.
- Expanded automated integration testing.
- Persistent Docker configuration for production deployment.

## 13. GitHub Repository

**Repository:** https://github.com/Samkelo19/RaceDay

**Final project branch:** `assignment-work`

**Direct project link:**

https://github.com/Samkelo19/RaceDay/tree/assignment-work

## 14. Conclusion

RaceDay provides a system for managing racing events and Participant registrations.

The application supports separate Organiser and Participant roles, event and category management, enrolments, and recording and viewing race results.

The main features were successfully demonstrated using ASP.NET Core MVC, a REST API, SQL Server and Docker.

The project demonstrates practical use of web application development, database integration, authentication, testing, containerisation and version control.
