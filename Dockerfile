# Stage 1: Build CSS dengan Tailwind
FROM node:20-alpine AS css-build
WORKDIR /src
COPY package*.json ./
RUN npm install
COPY . .
RUN npm run build:css

# Stage 2: Build .NET
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy csproj dan restore dependencies dulu (biar cache layer efisien)
COPY *.csproj ./
RUN dotnet restore

# Copy semua source code
COPY . ./

# Timpa wwwroot dengan hasil build CSS dari stage sebelumnya
COPY --from=css-build /src/wwwroot ./wwwroot

RUN dotnet publish -c Release -o /app/publish

# Stage 3: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .

# Cloud Run pakai env var PORT, defaultnya 8080
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "WMS-UnitedTracors-Blazor.dll"]