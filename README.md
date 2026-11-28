# Regnskab for grundejerforening

En webapplikation, der laver foreningens årsregnskab ud fra bankens kontobevægelser. Den bygger på opbygningen i *Regnskab 2025.xlsx* (Resultatopgørelse, Balance og Kassebog).

## Arkitektur

| Projekt | Ansvar |
|---|---|
| `AssociationAccounting.Domain` | Domænemodeller og regler: fordeling, kontingentopdeling, resultatopgørelse, afstemning, kontrol før årsafslutning og kategoriseringsmotor (regler → historik → mønstre) |
| `AssociationAccounting.Application` | Use cases og services (import, kategorisering, posteringer, rapporter, eksport) |
| `AssociationAccounting.Infrastructure` | EF Core/PostgreSQL (Npgsql), migrations, seed-data, Excel via ClosedXML (MIT-licens) |
| `AssociationAccounting.Web` | Blazor Web App (interaktiv server) med code-behind (`.razor.cs`) |
| `AssociationAccounting.Tests` | xUnit v3-tests |

### Vigtige regnskabsprincipper
* Bankposteringer gemmes uændret (beløb med fortegn og original tekst).
* Regnskabet beregnes ud fra **fordelingslinjer** (`TransactionAllocation`). Summen af linjerne skal være lig med bankbeløbet, før en postering kan godkendes.
* Kontingentsatser (kontingent/porto/rykker) sættes pr. år og bruges **kun** til forslag og kontrol. En indbetaling på 350 kr. bogføres som 350 kr. kontingent. Der bogføres aldrig manglende beløb.
* Afvigelser (mulig under-/overbetaling eller dobbeltbetaling) gemmes som `TransactionReview`. De er kun til information og påvirker hverken resultat eller beholdning.
* Beregnet ultimo = primo + SUM(bankposteringer). Difference = registreret ultimo − beregnet ultimo.
* Når et år afsluttes, fryses kategoristrukturen, så senere ændringer af kategorier ikke ændrer afsluttede regnskaber.

### Antagelser og uklarheder (bør bekræftes)
* Kategorier og kontonumre er taget fra 2025-regnskabet. Kassebogens typer er mappet sådan: Græs → 3005, Gebyr → 3008, Administration → 3009, Web → 3011, Julefrokost → 3013.
* I 2025 var kontingentet 300 kr., og et ekstra beløb på 50 kr. blev bogført som både porto og rykker. Derfor foreslår systemet ingen opdeling, når den kan tolkes på flere måder. Brugeren skal selv vælge.
* "Forudbetalt kontingent" og "Afventende betaling" er oprettet som passivkategorier. De påvirker balancen, men ikke resultatet.
* Budgettal kan indtastes pr. år og kategori. De vises kun, når de er udfyldt.
* Bankfilen har ingen kolonneoverskrifter og intet transaktions-ID: A=dato, B=tekst, C=beløb, D=saldo, E=valuta, F=ekstra tekst. Dubletter findes ud fra dato, beløb, tekst og saldo. De vises kun som advarsel og afvises ikke automatisk.

## Forudsætninger
* Docker Desktop
* Til udvikling: .NET 10 SDK

## Start med Docker Compose
```powershell
docker compose up -d --build
```
Applikationen kører på http://localhost:8080, og PostgreSQL er tilgængelig på `localhost:55432`.
Værdierne kan ændres med miljøvariabler eller i en `.env`-fil: `POSTGRES_DB`, `POSTGRES_USER`, `POSTGRES_PASSWORD`, `POSTGRES_PORT`, `WEB_PORT`.
Standardadgangskoden `postgres` er kun beregnet til lokal brug.

## Database
* Databasen oprettes automatisk ved opstart, og EF Core-migrations køres (`Database.MigrateAsync`). Ved første opstart oprettes kategorier og standardregler.
* Ny migration: `dotnet ef migrations add <Navn> -p src/AssociationAccounting.Infrastructure -s src/AssociationAccounting.Web -o Persistence/Migrations`
* Data ligger i Docker-volumen `association_accounting_pgdata`. Det overlever `docker compose down`, genstart og genskabelse af containere. **Brug ikke** `docker compose down -v`, for det sletter data.

## Backup og restore
```powershell
# Backup
docker compose exec -T db pg_dump -U postgres -Fc association_accounting > backup.dump
# Restore (overskriver data)
docker compose exec -T db pg_restore -U postgres -d association_accounting --clean --if-exists < backup.dump
```

## Kør lokalt uden Docker
```powershell
docker compose up -d db
dotnet run --project src/AssociationAccounting.Web
```

## Tests
```powershell
dotnet test --project tests/AssociationAccounting.Tests
```

## Brug
1. **Indstillinger**: Opret regnskabsåret (primo foreslås ud fra sidste års ultimo), og kontrollér kontingentsatserne.
2. **Import/Eksport**: Vælg bankens Excel-fil og se et preview med fejl og mulige dubletter. Bekræft derefter importen og kør automatisk kategorisering.
3. **Bankposteringer**: Filtrér, ret fordelingen, angiv bilagsnummer og kommentar, og godkend. Resultatopgørelsen til højre opdateres, når du gemmer.
4. **Beholdning**: Indtast ultimo ifølge banken, se differencen, og afslut året, når kontrollen er i orden. Et afsluttet år kan genåbnes efter bekræftelse.
5. **Eksport**: Hent Excel-filen med fanerne *Resultatopgørelse*, *Balance* og *Posteringer* (én række pr. fordelingslinje). Et år, der ikke er afsluttet, eksporteres med markeringen "FORELØBIGT".
