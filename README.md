# PERA MO 'TO

## Database setup

The server uses EF Core migrations with SQL Server. No migration runs automatically at startup. Set a connection string for the intended database in your local environment (do not commit credentials), then apply the migration manually from the repository root:

```powershell
$env:ConnectionStrings__Peramoto = '<SQL Server connection string>'
dotnet ef database update --project .\peramoto.Server\peramoto.Server.csproj --startup-project .\peramoto.Server\peramoto.Server.csproj
```

EF Core tooling also uses this environment variable when generating migrations or SQL scripts. The application reads the `Peramoto` connection string from ASP.NET Core configuration, including this environment variable. The database user needs appropriate permissions to create or update the target database. The `UseSingularTableNames` migration renames existing tables; apply pending migrations manually and back up the database first.

## Data integrity boundaries

The schema stores source observations and versioned budget facts separately from project identities. A known zero amount is distinct from an absent or unknown amount. Budget version `Reading` is required; use an empty string when the source has no reading. Never sum parent and child facts or duplicate an allocation across shared agencies or locations.

## FY2027 Bicam backend

Start the server with `ConnectionStrings__Peramoto` configured. The first request to a Bicam API route queues an import in the background. Until a snapshot is ready, the API responds with HTTP 202 and an `Importing` state; if import fails without an existing snapshot, it returns HTTP 503. With an existing snapshot, a failed refresh reports `Stale` while retaining the last published data.

- `GET /api/v1/bicam/2027`: source overview, attribution, snapshot ID and timestamps.
- `GET /api/v1/bicam/2027/projects?limit=25&q=clinic`: Bicam project source rows, ordered by snapshot-scoped ID. `limit` is 1–100; `q` searches the source title.
- For the next page, send `afterId` from `nextAfterId` and `batchId` from `snapshot.batchId` with the same search. If the published batch changed, the API returns HTTP 409; restart pagination.
- `GET /api/v1/bicam/2027/projects/{id}`: one source row, including its available version amounts and document links. These IDs identify rows in a snapshot, not confirmed cross-version project identities, and may change after a new import.

Amounts in project DTOs are decimal strings in PHP to avoid JavaScript precision loss. Zero is not the same as an unknown amount. BetterGov is an independent provider; retain its notice and source links. Its Bicam report is not necessarily the enacted GAA.

The importer uses a SQL Server application lock, stores source responses and fingerprints, checks department pagination and parent cycles, stages versioned facts, and atomically switches the published batch. It checks freshness at most every 30 minutes after success or five minutes after failure, and performs a full sweep at least every 24 hours when requested. An unchanged overview or changes sequence does not prove every source page is unchanged. The provider does not guarantee a dataset-wide snapshot token, so even a validated sweep cannot prove all pages came from one upstream revision.

## FY2027 Bicam map API

- `GET /api/v1/bicam/2027/map/filters` returns `snapshot`, available `areas` (including up to two ancestors) and `agencies` for mappable records.
- `GET /api/v1/bicam/2027/map/projects?south=4&north=22&west=116&east=127` requires a bounding box in degrees. South must not exceed north; west must not exceed east. Optional filters are `q`, `areaId` (the area or descendants up to two levels), and `agencyId`. `limit` is 1–500 (default 100).
- The response contains `items`, `pointCount`, `sourceRowCount`, `snapshot`, and continuation fields `nextAfterFactId` and `nextAfterLocationId`. Counts describe all matching points and distinct Bicam source rows in the viewport, before pagination; they are strings. To continue, send both continuation values as `afterFactId` and `afterLocationId`, plus `batchId` from the snapshot and the same bounds and filters. A changed published batch returns HTTP 409. Verified locations and identity links themselves are not frozen by the Bicam batch and may change between requests.
- Each point contains a snapshot-scoped source-row ID, location ID, coordinates, decimal-string allocation, agency details and source references. Points require a `Confirmed` project identity, a nonambiguous `Confirmed`/`SameProject` fact link, and an `Exact`/`Verified` location with source evidence. Ambiguous links, approximate locations and missing coordinates are excluded. The response does not provide geographic allocation totals because a budget fact can cover multiple locations and the schema does not establish a geographic split.

The current Bicam importer does not populate confirmed project identities, agency mappings or verified locations. Consequently the verified map may initially be empty even when budget rows exist. An evidence-based matching and verification process is still required; no locations are fabricated. Confirmed cross-version matching, GAA/expenditure/procurement imports, citizen reports and the remaining explorers are not implemented. Published-history immutability and geographical hierarchy validation are not enforced by the schema alone.

## Self-hosted geocoding candidates

Geocoding is disabled by default. Run a self-hosted Nominatim instance with Philippine OpenStreetMap data before enabling it. Nominatim requires its own PostgreSQL/PostGIS database; the application continues to use SQL Server. See the [Nominatim installation guide](https://nominatim.org/release-docs/latest/admin/Installation/) and the [community container guide](https://github.com/mediagis/nominatim-docker). The public OSM Nominatim endpoint must not be used by this bulk background worker.

For local development, start Docker Desktop and run the following from the repository root, substituting a strong local password. The supplied Compose file binds only to localhost, uses a persistent Docker volume and downloads the Philippines extract. Importing it can take significant time and disk space; see the container guide for resource tuning. Do not commit the password or expose the service publicly.

```powershell
$env:NOMINATIM_PASSWORD = '<choose-a-password>'
docker compose -f .\compose.nominatim.yaml up -d
docker compose -f .\compose.nominatim.yaml logs -f nominatim
```

Once the import completes, check `http://localhost:8080/status?format=json`; a JSON `status` of `0` indicates readiness. The supplied configuration does not automatically update OSM data. Manage updates and persistence according to the container guide.

After applying the migration, set `Geocoding:Enabled` to `true` and `Geocoding:BaseUrl` to the self-hosted service URL ending in `/` in local configuration. For example, when the self-hosted API is actually running at that address:

```json
"Geocoding": {
  "Enabled": true,
  "BaseUrl": "http://localhost:8080/"
}
```

The worker searches the full source-row title as provided, not a verified structured address. It makes at most one lookup per second per worker, uses a SQL Server application lock to prevent concurrent workers, caches identical requests for 30 days, and preserves the provider response. Titles shorter than four or longer than 500 characters are recorded as unsupported. Failed requests are logged and retried after one minute. Existing per-fact results are not automatically refreshed. Results are suggestions only: Nominatim may return a road or area centroid and does not establish that the project is located there. No review or approval workflow is implemented, and candidates are never promoted to verified points automatically.

`GET /api/v1/bicam/2027/map/candidates?south=4&north=22&west=116&east=127` returns unverified suggestions separately from verified map points. Each result includes `verificationStatus: Unverified`, provider place details, source-row evidence and OpenStreetMap attribution. Preserve that warning and attribution in the UI. The result count is for the viewport; `processedSourceRows` and `totalSourceRows` describe processing for the active snapshot. For the next page, send `nextAfterFactId` as `afterFactId` and `snapshot.batchId` as `batchId`, with the same bounds and search. A changed snapshot returns HTTP 409. An empty response can mean processing is disabled, pending, unsupported or unmatched; it does not mean no projects exist.

## SQL integration test

The server test project includes opt-in SQL Server integration tests. Set `PERAMOTO_SQL_TEST_CONNECTION` in the test runner's environment to a connection string for an instance where the test user may create and delete databases. The tests create uniquely named temporary databases and remove them when finished; they do not use the application database. Without this setting the SQL tests are skipped.