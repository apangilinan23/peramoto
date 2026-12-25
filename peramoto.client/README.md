# PERA MO ’TO frontend

The Angular application currently presents the FY2027 Bicam overview and project source rows supplied by BetterGov.PH, an independent provider. The report is not enacted law, and reported allocations do not establish spending or implementation.

## Development

Start the backend, then run `npm start` in this directory. The existing Angular development proxy forwards `/api` to the backend HTTPS URL (`https://localhost:7296` by default); `ASPNETCORE_HTTPS_PORT` or `ASPNETCORE_URLS` can override the target. The proxy accepts the development certificate.

The first request can start a background import. The page polls while the first snapshot is importing and identifies unavailable, stale, and refreshing snapshots. Project row IDs are scoped to a published snapshot; saved links may stop working after a refresh. Pagination restarts if the published snapshot changes.

The project map queries verified exact locations within the current map bounds, with available area, agency and title filters. A map can be empty until verified locations are imported. Geographic allocation totals are not available, and a single allocation can cover multiple locations. Map tiles come from [OpenStreetMap](https://www.openstreetmap.org/copyright); tile requests go directly to its servers and are subject to its [tile usage policy](https://operations.osmfoundation.org/policies/tiles/).

Run `npm run build` for a production build and `npm test -- --watch=false` for the unit tests.
