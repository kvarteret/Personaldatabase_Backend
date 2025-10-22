# Personaldatabase_Backend

Backend for the frontend which is following repo: https://github.com/kvarteret/Personaldatabase_Backend

## Requirements & Startup

- .NET 8 SDK
- Visual Studio eller lignende e kjekt å ha
- Åpn opp KvarteretBackend.sln og klikk IIS Express elns midt oppe på skjermen i Visual Studio
- Backend vil nå bygge og kjøres
- Start opp front-end og begynn eventyret

## Windows Setup

### 1. Installer Docker Desktop

Last ned og installer Docker Desktop fra: https://www.docker.com/products/docker-desktop/

### 2. Start MySQL Database

```powershell
docker run --name mysql -e MYSQL_ROOT_PASSWORD=password -p3306:3306 -d mysql:8
```

Hvis containeren allerede eksisterer:
```powershell
docker start mysql
```

### 3. Start Backend-serveren

```powershell
dotnet run
```

Backend kjører på **http://localhost:5000**

### 4. Koble frontend til lokal backend

Endre `src/app/constants.ts`:
```typescript
static BaseUrl = 'http://localhost:5000/api/';
```

### 5. Logg inn

- **Brukernavn:** `admin`
- **Passord:** `Password123` 

## Fedora Setup

### Steg-for-steg:

1. **Installer Docker:**
   ```bash
   sudo dnf install docker
   sudo systemctl start docker
   sudo systemctl enable docker
   ```

2. **Installer .NET 8 SDK:**
   ```bash
   sudo dnf install dotnet-sdk-8.0
   sudo dnf install aspnetcore-runtime-8.0
   ```

3. **Start MySQL Database:**
   ```bash
   sudo docker run --name mysql -e MYSQL_ROOT_PASSWORD=password -p3306:3306 -d mysql:8
   ```
   
   Alternativt hvis containeren allerede eksisterer:
   ```bash
   sudo docker rm -f mysql; docker run --name mysql -e MYSQL_ROOT_PASSWORD=password -p3306:3306 -d mysql:8
   ```

4. **Start Backend:**
   ```bash
   dotnet run
   ```

5. **Logg inn:**
   - Brukernavn: `admin`
   - Passord får du av andre i E-tjenesten

6. **Start Frontend:**
   - Åpne `Personaldatabase_Frontend` i VSCode
   - Følg instruksjonene i README.md i `Personaldatabase_Frontend`

Etter dette har du både API-et og frontenden kjørende lokalt.

[Install the .NET SDK or the .NET Runtime on Fedora](https://learn.microsoft.com/en-us/dotnet/core/install/linux-fedora?tabs=dotnet8)

## GitHub Guidelines

We will be using the git-flow idea to the structure of our repository. This means that we will have additional branches in the project:

- Master branch will be containing release history of the project.
- Develop branch will serve as an integration branch where we will be able to merge individual branches into
- Other branches are branches that will be created for each developer

To push something, you should create it first in your own branch, then make a pull request to merge it. If it is a hotfix, then just push it directly to develop. NEVER FORCE PUSH!

## Tilkobling til Azure Database

For å koble seg til databasen brukes linjen: `var connString = builder.Configuration.GetConnectionString("KvarteretConnection");` i `Program.cs`.

Den importerer stringen fra `appsettings.json` eller fra en connection string listing i App Servicen som kjører koden. I Azure, burde den være tilgjengelig under **personaldatabasen-api** > **Settings** >**Environment variables**. Her er det en fane som heter "Connection strings".

Det som står i `appsettings.json` brukes bare for lokal utvikling.
