RaceDay — Event Management System
RaceDay is an ASP.NET Core racing-event application with a REST API and an MVC website. Organisers can create events, manage categories and enrolments, and record results. Participants can register, enrol in events, manage their profiles, and view their results.
Project status: Core Organiser and Participant workflows were manually tested using Docker containers and a SQL Server database on 21 November 2026. This README describes the observed setup and tests; it does not claim that every feature or deployment configuration has been verified.

Project structure
Project	Purpose
RaceDay.API	ASP.NET Core REST API, authentication, data access and business rules
RaceDay.MVC	Web interface for Organisers and Participants
RaceDay.Tests	Automated tests for API functionality
.github/workflows	GitHub Actions workflow files


Technologies
- C# and ASP.NET Core (Web API and MVC)
- Entity Framework Core and SQL Server
- Cookie-based authentication and role-based access control
- Docker for container-based testing
- Azure Blob Storage/Azurite integration for event images (container connectivity not verified in this test)
- Git and GitHub
Features
Organiser: Register and log in; create, view, edit and delete racing events; manage race categories; view event enrolments; record participant finishing times and positions.

Participant: Register and log in; browse events and categories; enrol in an event; view enrolments and race results; view and update profile details.
Getting started (beginner-friendly)
Requirements
- Visual Studio with ASP.NET and web development support, or the .NET SDK appropriate for the solution
- SQL Server or SQL Server in Docker
- Docker Desktop (for container testing)
- Git (to clone the repository)
Get the project
git clone --branch assignment-work https://github.com/Samkelo19/RaceDay.git
cd RaceDay
The repository is private. The reviewer must have GitHub access before cloning.

Run from Visual Studio
1. Open RaceDay.slnx in Visual Studio.
2. Configure the API's ConnectionStrings:DefaultConnection to point to a SQL Server database you control. Do not commit real passwords.
3. Apply Entity Framework Core migrations for RaceDay.API (using the Package Manager Console):
   Update-Database -Project RaceDay.API -StartupProject RaceDay.API
4. Start the API and MVC projects. Check the API base URL configured for RaceDay.MVC (setting RaceDayApi:BaseUrl) matches the running API.
5. Open the MVC website in your browser and register an Organiser or Participant account.
Docker testing configuration
The following container layout was used in manual testing:
Service	Local URL / connection	Purpose
MVC	http://localhost:8090	Web application
API	http://localhost:8091	REST API
SQL Server	127.0.0.1,1433	Database from the host machine


The containers were connected through the raceday-network Docker network. The API connected to SQL Server using the container hostname raceday-sql rather than localhost. The SQL Server data was stored in the Docker volume raceday-sql-data.

Note: Docker images, network, SQL Server credentials, API base URL, and connection strings must be configured for the target computer. Do not paste example secrets into source control. Docker deployment is not necessarily a single-command setup in this repository.
How to use
Organiser workflow
1. Register or log in with the Organiser role.
2. Open Manage Events and create a racing event.
3. Open Manage Categories and create a category linked to that event.
4. Open Manage Enrolments to see registered participants.
5. Open Manage Results, choose an enrolled participant, enter their finishing time (HH:mm:ss) and position, then save.
Participant workflow
1. Register or log in with the Participant role.
2. Browse events and open an event's details.
3. Choose a race category and confirm enrolment.
4. Open My Enrolments to check registration.
5. Open My Results to see recorded finishing times and positions.
6. Open My Profile to view or edit account details.
Manual testing results
Test	Outcome
Organiser registration and login	Passed
Event create, view, edit, delete	Passed
Race category create, view, edit, delete	Passed
Participant registration and login	Passed
Participant enrolment and enrolment lookup	Passed
Organiser enrolment lookup	Passed
Organiser result recording	Passed
Participant result viewing	Passed
Participant profile viewing and editing	Passed
Visual Studio solution build	Succeeded
Docker image-upload integration	Not confirmed


Screenshots
Screenshots below are from the manual Docker test session. The test accounts, enrolment IDs and race results are demonstration data.

Organiser — event enrolments

Organiser — results event selection

Organiser — record a race result

Organiser — saved race result

Participant — my race results

Participant — my profile

GitHub — final assignment-work branch

Demo video
Demo video URL: Add your actual recorded demonstration link here before submission, if required by your lecturer.

Suggested demonstration sequence: Organiser login → event and category → Participant enrolment → Organiser result entry → Participant result and profile → Docker containers and GitHub repository.
Current stage and possible improvements
- Current stage: Main event-management and participant workflows implemented and tested locally in Docker.
- Possible improvements: Persist Docker Data Protection keys across container recreation; validate Azure Blob/Azurite access from Docker; improve UI and validation; add more automated integration tests; document a reproducible Docker Compose setup.
Repository and submission
Project branch: assignment-work

The master and assignment-work branches have different commit histories. Use the assignment-work link to review the completed work; do not assume that the master branch contains these changes.
