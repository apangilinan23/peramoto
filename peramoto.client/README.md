# PERA MO ’TO frontend

The Angular application currently presents the FY2027 Bicam overview and project source rows supplied by BetterGov.PH, an independent provider. The report is not enacted law, and reported allocations do not establish spending or implementation.

## Development

Start the backend, then run `npm start` in this directory. The existing Angular development proxy forwards `/api` to the backend HTTPS URL (`https://localhost:7296` by default); `ASPNETCORE_HTTPS_PORT` or `ASPNETCORE_URLS` can override the target. The proxy accepts the development certificate.

The first request can start a background import. The page polls while the first snapshot is importing and identifies unavailable, stale, and refreshing snapshots. Project row IDs are scoped to a published snapshot; saved links may stop working after a refresh. Pagination restarts if the published snapshot changes.

The project map queries verified exact locations within the current map bounds, with available area, agency and title filters. A map can be empty until verified locations are imported. Geographic allocation totals are not available, and a single allocation can cover multiple locations. Map tiles come from [OpenStreetMap](https://www.openstreetmap.org/copyright); tile requests go directly to its servers and are subject to its [tile usage policy](https://operations.osmfoundation.org/policies/tiles/).

The unverified place-name layer uses the local PSGC gazetteer endpoint. Matches can be ambiguous or unrelated; map points represent administrative areas, not project sites. Province-only matches are listed without a marker. Results are paginated across the Philippines, not filtered to the map view. The layer is hidden while unsupported area or agency filters are applied. Names and codes are from the Philippine Statistics Authority PSGC; administrative reference points are derived from PSA/NAMRIA boundaries via Tenasia/ph-psgc and faeldon/philippines-json-maps.

The map title search offers place-name suggestions from the local gazetteer. Choosing a suggestion fills in the title search; apply the filters to search. Matching names do not verify project locations or distinguish places with the same name.

Selecting a map pin opens a brief popup with a link to its snapshot-scoped project source row. Unverified suggestions are labeled as such, and a changed snapshot requires returning to the map for current results.

Run `npm run build` for a production build and `npm test -- --watch=false` for the unit tests.
