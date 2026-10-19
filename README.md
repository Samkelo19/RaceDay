# RaceDay

## 1. Project Title

RaceDay — Sports Event Management REST API

## 2. Project Description

RaceDay is a sports event management API developed for running, walking and cycling events in South Africa.

The system allows event organisers to manage sporting events, race categories, enrolments and results. Participants can register accounts, view available events, enrol in races and access their own results.

The application was developed using C#, ASP.NET Core Web API, Entity Framework Core and SQL Server.

## 3. Demonstration Video and Screenshots

### Demonstration Video

Unlisted YouTube video: **[Insert your video link here]**

### Project Screenshots

![RaceDay Screenshot 1](https://github.com/user-attachments/assets/cb3a6a53-87af-4bf9-9fb1-8a51321d4894)

![RaceDay Screenshot 2](https://github.com/user-attachments/assets/b2d1f7ba-04c6-4d0b-9376-db0bc7512a5d)

### Automated Tests

The project includes xUnit automated tests for authentication, event management and race enrolments.

The latest verified local test results were:

- 19 tests passed
- 0 tests failed
- 0 tests skipped

**Test evidence:** [Insert screenshot showing 19 passing tests]

### GitHub Actions

GitHub Actions automatically builds and tests the project.

The following workflows are configured:

- RaceDay API CI
- Verify Files and Folders

Both workflows have passed successfully on the `main` branch.

**CI evidence:** [Insert screenshot showing successful GitHub Actions runs]

## 4. System Requirements

Install the following software:

1. Visual Studio with ASP.NET development support
2. .NET 10 SDK
3. SQL Server or SQL Server Express LocalDB
4. Git
5. SQL Server Management Studio (optional)

## 5. Installation and Setup

### Step 1: Clone the repository

```bash
git clone https://github.com/EMKNDW/prog6212-g2-2026-poe-samkelo19.git
```

### Step 2: Open the solution

Open `RaceDay.slnx` in Visual Studio.

### Step 3: Restore dependencies

Open Developer PowerShell and run:

```bash
dotnet restore RaceDay.slnx
```

### Step 4: Configure the database

Open `RaceDay.API/appsettings.json`.

Configure the SQL Server connection string for your environment.

Do not commit database passwords or secrets.

### Step 5: Apply database migrations

Ensure the `dotnet-ef` tool is installed, then run:

```bash
dotnet ef database update --project RaceDay.API --startup-project RaceDay.API
```

### Step 6: Run the application

Select `RaceDay.API` as the startup project in Visual Studio and press **F5**.

Open the Swagger interface provided by the application.

## 6. API Functionality

### Authentication

- Register users
- Log in
- Log out
- Cookie-based authentication
- Role-based authorization

### Organiser Features

- Create events
- Update events
- Delete events
- Manage event categories
- View enrolments for owned events
- Record race results

### Participant Features

- Browse available events
- View race categories
- Enrol in sporting events
- View personal enrolments
- View personal results

### User Profiles

- View personal profile
- Update personal profile

## 7. Testing the API

Use Swagger to test the endpoints.

Example workflow:

1. Register an Organiser.
2. Log in as the Organiser.
3. Create a sporting event.
4. Add an event category.
5. Log out.
6. Register or log in as a Participant.
7. View available events.
8. Enrol in an event.
9. View personal enrolments.
10. Log in as the Organiser to record a result.
11. Log in as the Participant to view the result.

## 8. Automated Testing

Build the solution:

```bash
dotnet build RaceDay.slnx --configuration Release
```

Run automated tests:

```bash
dotnet test RaceDay.slnx --configuration Release --no-build
```

The tests cover successful requests and selected failure scenarios, including invalid registration details, duplicate enrolments and event ownership checks.

## 9. GitHub Actions

The repository uses GitHub Actions to:

- Restore project dependencies
- Build the application
- Run automated tests
- Validate repository structure

Workflow files are stored in `.github/workflows/`.

## 10. Current Project Status

**Stage:** Part 2 — REST API implementation.

### Implemented Features

- ASP.NET Core REST API
- SQL Server database integration
- Entity Framework Core migrations
- Authentication and authorization
- Event and category management
- Race enrolments and results
- Swagger API documentation
- Automated tests
- GitHub Actions CI

### Future Improvements

- Online race entry payments
- Email confirmations
- Event capacity management
- Improved results reporting
- Web and mobile frontend
