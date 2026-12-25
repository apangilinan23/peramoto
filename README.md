# PERA MO 'TO

## No fancy architecture implemented

## Database setup

The server uses EF Core migrations with SQL Server. No migration runs automatically at startup. Set a connection string for the intended database in your local environment (do not commit credentials), then apply the migration manually from the repository root:

```powershell
$env:ConnectionStrings__Peramoto = '<SQL Server connection string>'
dotnet ef database update --project .\peramoto.Server\peramoto.Server.csproj --startup-project .\peramoto.Server\peramoto.Server.csproj
```

EF Core tooling also uses this environment variable when generating migrations or SQL scripts. The application reads the `Peramoto` connection string from ASP.NET Core configuration, including this environment variable. The database user needs appropriate permissions to create or update the target database. The `UseSingularTableNames` migration renames existing tables; apply pending migrations manually and back up the database first.

Published builds exclude `appsettings.Development.json`; configure the production connection string through the hosting environment rather than publishing local settings.

## Data integrity boundaries

The schema stores source observations and versioned budget facts separately from project identities. A known zero amount is distinct from an absent or unknown amount. Budget version `Reading` is required; use an empty string when the source has no reading. Never sum parent and child facts or duplicate an allocation across shared agencies or locations.

## FY2027 Bicam backend

Start the server with `ConnectionStrings__Peramoto` configured. The first request to a Bicam API route queues an import in the background. Until a snapshot is ready, the API responds with HTTP 202 and an `Importing` state; if import fails without an existing snapshot, it returns HTTP 503. With an existing snapshot, a failed refresh reports `Stale` while retaining the last published data.

- `GET /api/v1/bicam/2027`: source overview, attribution, snapshot ID and timestamps.
- `GET /api/v1/bicam/2027/projects?limit=25&q=clinic`: Bicam project source rows, ordered by snapshot-scoped ID. `limit` is 1–100; `q` searches the source title.
- For the next page, send `afterId` from `nextAfterId` and `batchId` from `snapshot.batchId` with the same search. If the published batch changed, the API returns HTTP 409; restart pagination.
- `GET /api/v1/bicam/2027/projects/{id}`: one source row, including its available version amounts and document links. These IDs identify rows in a snapshot, not confirmed cross-version project identities, and may change after a new import.

The project detail view shows the reported Bicam amount and any available agency, region, status labels and document links. Source headings and NEP, House and Senate allocations are not displayed. It does not infer a program from a parent row or infer legislative actions from missing amounts.

Amounts in project DTOs are decimal strings in PHP to avoid JavaScript precision loss. Zero is not the same as an unknown amount. BetterGov is an independent provider; retain its notice and source links. Its Bicam report is not necessarily the enacted GAA.

The importer uses a SQL Server application lock, stores source responses and fingerprints, checks department pagination and parent cycles, stages versioned facts, and atomically switches the published batch. It checks freshness at most every 30 minutes after success or five minutes after failure, and performs a full sweep at least every 24 hours when requested. An unchanged overview or changes sequence does not prove every source page is unchanged. The provider does not guarantee a dataset-wide snapshot token, so even a validated sweep cannot prove all pages came from one upstream revision.

## FY2027 Bicam map API

- `GET /api/v1/bicam/2027/map/filters` returns `snapshot`, available `areas` (including up to two ancestors) and `agencies` for mappable records.
- `GET /api/v1/bicam/2027/map/projects?south=4&north=22&west=116&east=127` requires a bounding box in degrees. South must not exceed north; west must not exceed east. Optional filters are `q`, `areaId` (the area or descendants up to two levels), and `agencyId`. `limit` is 1–500 (default 100).
- The response contains `items`, `pointCount`, `sourceRowCount`, `snapshot`, and continuation fields `nextAfterFactId` and `nextAfterLocationId`. Counts describe all matching points and distinct Bicam source rows in the viewport, before pagination; they are strings. To continue, send both continuation values as `afterFactId` and `afterLocationId`, plus `batchId` from the snapshot and the same bounds and filters. A changed published batch returns HTTP 409. Verified locations and identity links themselves are not frozen by the Bicam batch and may change between requests.
- Each point contains a snapshot-scoped source-row ID, location ID, coordinates, decimal-string allocation, agency details and source references. Points require a `Confirmed` project identity, a nonambiguous `Confirmed`/`SameProject` fact link, and an `Exact`/`Verified` location with source evidence. Ambiguous links, approximate locations and missing coordinates are excluded. The response does not provide geographic allocation totals because a budget fact can cover multiple locations and the schema does not establish a geographic split.

The current Bicam importer does not populate confirmed project identities, agency mappings or verified locations. Consequently the verified map may initially be empty even when budget rows exist. An evidence-based matching and verification process is still required; no locations are fabricated. Confirmed cross-version matching, GAA/expenditure/procurement imports, citizen reports and the remaining explorers are not implemented. Published-history immutability and geographical hierarchy validation are not enforced by the schema alone.

## Offline place-name suggestions

The map uses a bundled local gazetteer by default; Docker, PostgreSQL and Nominatim are not required. The application database remains SQL Server. The gazetteer contains Philippine Statistics Authority [PSGC](https://psa.gov.ph/classification/psgc) names and codes from 2Q 2026, distributed by [Tenasia/ph-psgc](https://github.com/Tenasia/ph-psgc/tree/2026-Q2). City and municipality reference points are derived from PSA/NAMRIA 4Q 2023 boundaries via [faeldon/philippines-json-maps](https://github.com/faeldon/philippines-json-maps); its MIT notice is included alongside the data. Administrative boundaries and names may have changed since those releases.

`GET /api/v1/bicam/2027/map/gazetteer?limit=30&q=baguio` returns source rows containing possible city, municipality or province names, with all matching places and source evidence. Names are matched as whole tokens, ignoring case and accents; matches can be ambiguous, unrelated, incomplete or incorrect. A reference point represents an administrative area, **not** a project site. Province-only matches and places without a known point have null coordinates and appear in the list without a marker. These matches are never promoted to verified locations.

`GET /api/v1/bicam/2027/map/place-names?q=ba&limit=10` suggests distinct place-name search terms from the local gazetteer. The query must contain 2–100 characters and the limit is 1–20 (default 10). Matching ignores case and accents and includes city-name aliases. Suggestions are title-search terms, not geographic filters; identical names are combined and selecting one does not disambiguate a location. This endpoint does not require a published snapshot.

Results are not filtered by map bounds, agency or verified-area filters. Use `nextAfterId` as `afterId` with `snapshot.batchId` as `batchId` and the same search to continue; an altered snapshot returns HTTP 409. The frontend hides suggestions while unsupported agency or area filters are active and displays only loaded pages. No database migration or geocoding worker is needed for the local matcher.

The previous Nominatim integration and `/map/candidates` endpoint remain available for existing data. The worker now requires `Geocoding:Provider` set to `Nominatim`, `Geocoding:Enabled` set to `true`, and a self-hosted `Geocoding:BaseUrl`; existing configurations without that explicit provider use the offline matcher only. The public OSM Nominatim endpoint must not be used by the bulk worker. Container logs may contain credentials; do not share them. Existing geocode results remain in SQL Server and are not used by the new map layer.

## Bicam architecture and tests

The Bicam controller only binds HTTP parameters and translates domain results to the existing response codes and payloads. `Domain/Bicam` contains snapshot, project, map and gazetteer services, each with its own interface. Validation, snapshot availability, continuation tokens, source-evidence parsing, amount formatting and verified-location eligibility belong to the domain. Local place-name matching also runs in the domain; the BetterGov adapter loads the bundled reference data.

Repository interfaces return materialized domain read models, never EF queries. `Data/Repositories` implements the SQL queries. A scoped `IBicamUnitOfWork` owns these repositories over the same dependency-injected `PeramotoDbContext` and exposes `SaveChangesAsync` for committing tracked changes; the read-only Bicam endpoints do not commit writes. The container owns context disposal. Background import/geocoding workflows and their existing transaction/application-lock behavior are unchanged by this controller refactor. No schema migration is required.

Domain tests substitute repositories and refresh requests without a database or network. Controller tests protect HTTP behavior and interface-only dependencies; SQL tests exercise the concrete repositories, including verified-location filtering and pagination.

```powershell
dotnet test .\peramoto.Server.Tests\peramoto.Server.Tests.csproj
```

## SQL integration test

The server test project includes opt-in SQL Server integration tests. Set `PERAMOTO_SQL_TEST_CONNECTION` in the test runner's environment to a connection string for an instance where the test user may create and delete databases. The tests create uniquely named temporary databases and remove them when finished; they do not use the application database. Without this setting the SQL tests are skipped.