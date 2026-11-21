
# Stage 1: Build the RaceDay MVC website
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

# Copy the MVC project files
COPY RaceDay.MVC/ ./RaceDay.MVC/

# Restore NuGet packages
RUN dotnet restore "RaceDay.MVC/RaceDay.MVC.csproj"

# Publish the MVC application
RUN dotnet publish "RaceDay.MVC/RaceDay.MVC.csproj" \
    -c Release \
    -o /app/publish \
    --no-restore

# Stage 2: Run the website
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final

WORKDIR /app

# Configure the website port
ENV ASPNETCORE_URLS=http://+:8080

EXPOSE 8080

# Copy the published files
COPY --from=build /app/publish .

# Start RaceDay.MVC
ENTRYPOINT ["dotnet", "RaceDay.MVC.dll"]
