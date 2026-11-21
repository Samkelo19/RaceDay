
# Stage 1: Build the RaceDay API
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

# Copy the API project files
COPY RaceDay.API/ ./RaceDay.API/

# Restore NuGet packages
RUN dotnet restore "RaceDay.API/RaceDay.API.csproj"

# Publish the application
RUN dotnet publish "RaceDay.API/RaceDay.API.csproj" \
    -c Release \
    -o /app/publish \
    --no-restore

# Stage 2: Run the application
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final

WORKDIR /app

# Configure the application port
ENV ASPNETCORE_URLS=http://+:8080

EXPOSE 8080

# Copy the published application
COPY --from=build /app/publish .

# Start RaceDay.API
ENTRYPOINT ["dotnet", "RaceDay.API.dll"]
