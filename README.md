# Personaldatabase_Backend

Backend for the frontend which is following repo: https://github.com/kvarteret/Personaldatabase_Frontend

## License

Copyright © Kvarteret. This project is licensed under the [GNU General Public License v3.0](LICENSE).

## Requirements & Startup

- .net 8 sdk
- Visual Studio eller lignende e kjekt å ha
- Åpn opp KvarteretBackend.sln og klikk IIS Express elns midt oppe på skjermen i Visual Studio
- Backend vil nå bygge og kjøres
- Start opp front-end og begynn eventyret

## Kjøre på fedora

1. `sudo dnf install dotnet-sdk-8.0`
2. `sudo dnf install aspnetcore-runtime-8.0` eller `sudo dnf install dotnet-runtime-8.0`
3. kjør `sudo docker run --name mysql -e MYSQL_ROOT_PASSWORD=password -p3306:3306 -d mysql:8`, alt: `sudo docker rm -f mysql; docker run --name mysql -e MYSQL_ROOT_PASSWORD=password -p3306:3306 -d mysql:8`. Da starter du en lokal mysql database i en docker container.
3. Åpne terminalen i root-mappen og kjør `dotnet run`
4. Om alt gikk fint, kan du nå logge inn med bruker `admin`. passord får du av andre i E-tjenesten.
5. Åpne `Personaldatabase_Frontend` i VSCode
6. Følg instruksjonene i README.md i `Personaldatabase_Frontend` for å kjøre på localhost

Etter dette har du både API-et og frontenden kjørende lokalt.

[Install the .NET SDK or the .NET Runtime on Fedora](https://learn.microsoft.com/en-us/dotnet/core/install/linux-fedora?tabs=dotnet8)

### GitHub Guidelines

We will be using the git-flow idea to the structure of our repository. This means that we will have additional branches in the project:

- Master branch will be containing release history of the project.
- Develop branch will serve as an integration branch where we will be able to merge individual branches into
- Other branches are branches that will be created for each developer

To push something, you should create it first in your own branch, then make a pull request to merge it. If it is a hotfix, then just push it directly to develop. NEVER FORCE PUSH!


## Tilkobling til Azure Database

For å koble seg til databasen brukes linjen: `var connString = builder.Configuration.GetConnectionString("KvarteretConnection");` i `Program.cs`.

Den importerer stringen fra `appsettings.json` eller fra en connection string listing i App Servicen som kjører koden. I Azure, burde den være tilgjengelig under **personaldatabasen-api** > **Settings** >**Environment variables**. Her er det en fane som heter "Connection strings".

Det som står i `appsettings.json` brukes bare for lokal utvikling. 