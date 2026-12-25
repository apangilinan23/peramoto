import { HttpErrorResponse } from '@angular/common/http';
import { ViewportScroller } from '@angular/common';
import { AfterViewInit, Component, ElementRef, OnDestroy, ViewChild } from '@angular/core';
import { Router } from '@angular/router';
import * as L from 'leaflet';
import { Subscription } from 'rxjs';
import {
  BicamApi, BicamCandidateQuery, BicamMapArea, BicamMapCandidate, BicamMapPoint, BicamMapQuery, BicamSnapshot, GazetteerPlace, formatAmount
} from './bicam-api';

@Component({
  selector: 'app-project-map',
  standalone: false,
  templateUrl: './project-map.html',
  styleUrl: './project-map.css'
})
export class ProjectMap implements AfterViewInit, OnDestroy {
  @ViewChild('map') private mapElement!: ElementRef<HTMLDivElement>;
  snapshot: BicamSnapshot | null = null;
  areas: BicamMapArea[] = [];
  agencies: { id: string; name: string }[] = [];
  points: BicamMapPoint[] = [];
  q = '';
  searchText = '';
  placeSuggestions: string[] = [];
  placeSuggestionsLoading = false;
  placeSuggestionsQueried = false;
  placeSuggestionsError = '';
  placeSearchFocused = false;
  activePlaceIndex = -1;
  areaId = '';
  agencyId = '';
  loading = true;
  loaded = false;
  error = '';
  notice = '';
  coverageNote = '';
  nextFactId: string | null = null;
  nextLocationId: string | null = null;
  showCandidates = true;
  candidates: BicamMapCandidate[] = [];
  candidatesLoading = false;
  candidatesLoaded = false;
  candidateError = '';
  nextCandidateId: string | null = null;
  candidateCoverageNote = '';
  candidateAttribution = '';
  readonly formatAmount = formatAmount;
  private map?: L.Map;
  private markers = L.layerGroup();
  private candidateMarkers = L.layerGroup();
  private filtersRequest?: Subscription;
  private pointsRequest?: Subscription;
  private candidateRequest?: Subscription;
  private placeSuggestionsRequest?: Subscription;
  private retryTimer?: ReturnType<typeof setTimeout>;
  private moveTimer?: ReturnType<typeof setTimeout>;
  private placeSuggestionsTimer?: ReturnType<typeof setTimeout>;
  private pageQuery: BicamMapQuery | null = null;
  private candidateBatchId: string | null = null;
  private focusPlaceSearch = false;

  constructor(private api: BicamApi, private router: Router, private viewport: ViewportScroller) {}

  get pageQueryReady(): boolean {
    return this.pageQuery !== null;
  }

  ngAfterViewInit(): void {
    this.map = L.map(this.mapElement.nativeElement, {
      minZoom: 3,
      maxBounds: [[-85, -180], [85, 180]],
      maxBoundsViscosity: 1
    });
    L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png', {
      maxZoom: 19,
      noWrap: true,
      attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors'
    }).addTo(this.map);
    this.markers.addTo(this.map);
    this.candidateMarkers.addTo(this.map);
    this.map.fitBounds([[4, 116], [22, 127]]);
    this.map.on('moveend', () => {
      clearTimeout(this.moveTimer);
      this.resetPoints(true);
      this.loading = true;
      this.moveTimer = setTimeout(() => {
        if (this.snapshot?.batchId && !this.filtersRequest) this.loadPoints(false, false, true);
        else if (!this.filtersRequest) this.loadFilters();
      }, 250);
    });
    this.loadFilters();
  }

  ngOnDestroy(): void {
    clearTimeout(this.retryTimer);
    clearTimeout(this.moveTimer);
    clearTimeout(this.placeSuggestionsTimer);
    this.filtersRequest?.unsubscribe();
    this.pointsRequest?.unsubscribe();
    this.candidateRequest?.unsubscribe();
    this.placeSuggestionsRequest?.unsubscribe();
    this.map?.remove();
  }

  applyFilters(query: string, areaId: string, agencyId: string): void {
    this.q = query.trim().slice(0, 200);
    this.searchText = this.q;
    this.closePlaceSuggestions();
    this.areaId = areaId;
    this.agencyId = agencyId;
    this.focusPlaceSearch = !!this.q;
    this.notice = '';
    clearTimeout(this.moveTimer);
    this.resetPoints();
    if (this.snapshot?.batchId && !this.filtersRequest) this.loadPoints();
    else if (!this.filtersRequest) this.loadFilters();
  }

  onPlaceSearchInput(value: string): void {
    this.searchText = value.slice(0, 200);
    this.placeSuggestionsRequest?.unsubscribe();
    clearTimeout(this.placeSuggestionsTimer);
    this.placeSuggestions = [];
    this.activePlaceIndex = -1;
    this.placeSuggestionsError = '';
    this.placeSuggestionsLoading = false;
    this.placeSuggestionsQueried = false;
    const query = this.searchText.trim();
    if (query.length < 2 || query.length > 100) return;
    this.placeSuggestionsLoading = true;
    this.placeSuggestionsTimer = setTimeout(() => {
      this.placeSuggestionsRequest = this.api.placeNames(query).subscribe({
        next: response => {
          this.placeSuggestionsLoading = false;
          if (!response.body || !('items' in response.body) || !Array.isArray(response.body.items)) {
            this.placeSuggestionsError = 'Place suggestions are unavailable. You can still search manually.';
            return;
          }
          this.placeSuggestions = response.body.items;
          this.placeSuggestionsQueried = true;
        },
        error: () => {
          this.placeSuggestionsLoading = false;
          this.placeSuggestionsError = 'Place suggestions are unavailable. You can still search manually.';
        }
      });
    }, 250);
  }

  selectPlaceSuggestion(place: string): void {
    this.searchText = place;
    this.closePlaceSuggestions();
  }

  onPlaceSearchKeydown(event: KeyboardEvent): void {
    if (event.key === 'Escape') {
      this.closePlaceSuggestions();
    } else if (this.placeSuggestions.length && (event.key === 'ArrowDown' || event.key === 'ArrowUp')) {
      event.preventDefault();
      const step = event.key === 'ArrowDown' ? 1 : -1;
      this.activePlaceIndex = this.activePlaceIndex < 0
        ? (step > 0 ? 0 : this.placeSuggestions.length - 1)
        : (this.activePlaceIndex + step + this.placeSuggestions.length) % this.placeSuggestions.length;
    } else if (event.key === 'Enter' && this.activePlaceIndex >= 0) {
      event.preventDefault();
      this.selectPlaceSuggestion(this.placeSuggestions[this.activePlaceIndex]);
    }
  }

  closePlaceSuggestions(): void {
    clearTimeout(this.placeSuggestionsTimer);
    this.placeSuggestionsRequest?.unsubscribe();
    this.placeSuggestions = [];
    this.activePlaceIndex = -1;
    this.placeSuggestionsLoading = false;
    this.placeSuggestionsQueried = false;
    this.placeSuggestionsError = '';
  }

  retry(): void {
    this.notice = '';
    this.loadFilters();
  }

  loadMore(): void {
    if (this.loading || !this.pageQuery || !this.nextFactId || !this.nextLocationId) return;
    this.loadPoints(true);
  }

  openPoint(point: BicamMapPoint): void {
    if (this.pageQuery) this.openRow(point.id, this.pageQuery.batchId, false);
  }

  toggleCandidates(enabled: boolean): void {
    this.showCandidates = enabled;
    this.resetCandidates();
    if (enabled && this.pageQuery && !this.areaId && !this.agencyId) this.loadCandidates();
  }

  refreshCandidates(): void {
    if (!this.showCandidates || !this.pageQuery || this.areaId || this.agencyId) return;
    this.resetCandidates();
    this.loadCandidates();
  }

  loadMoreCandidates(): void {
    if (!this.candidatesLoading && this.nextCandidateId) this.loadCandidates(true);
  }

  openCandidate(candidate: BicamMapCandidate): void {
    if (this.candidateBatchId) this.openRow(candidate.id, this.candidateBatchId, true);
  }

  private openRow(id: string, batchId: string, unverified: boolean): void {
    void this.router.navigate(['/'], {
      queryParams: { project: id, batchId, from: unverified ? 'unverified' : null },
      queryParamsHandling: 'merge',
      fragment: 'project-details'
    }).then(navigated => {
      const current = this.router.parseUrl(this.router.url).queryParams;
      if (navigated || (current['project'] === id && current['batchId'] === batchId)) {
        this.viewport.scrollToAnchor('project-details');
      }
    });
  }

  private resetCandidates(): void {
    this.candidateRequest?.unsubscribe();
    this.candidates = [];
    this.candidateMarkers.clearLayers();
    this.candidatesLoading = false;
    this.candidatesLoaded = false;
    this.candidateError = '';
    this.nextCandidateId = null;
    this.candidateCoverageNote = '';
    this.candidateAttribution = '';
    this.candidateBatchId = null;
  }

  private resetPoints(preserveCandidates = false): void {
    this.pointsRequest?.unsubscribe();
    if (!preserveCandidates) this.resetCandidates();
    this.points = [];
    this.markers.clearLayers();
    this.nextFactId = null;
    this.nextLocationId = null;
    this.pageQuery = null;
    this.loaded = false;
    this.error = '';
    this.coverageNote = '';
  }

  private waitForImport(snapshot: BicamSnapshot): void {
    this.snapshot = snapshot;
    this.resetPoints();
    this.loading = false;
    clearTimeout(this.retryTimer);
    this.retryTimer = setTimeout(() => this.loadFilters(), 5000);
  }

  private loadFilters(restarted = false): void {
    clearTimeout(this.retryTimer);
    clearTimeout(this.moveTimer);
    this.filtersRequest?.unsubscribe();
    this.resetPoints();
    this.loading = true;
    this.error = '';
    this.filtersRequest = this.api.mapFilters().subscribe({
      next: response => {
        this.filtersRequest = undefined;
        if (response.status === 202 && response.body) {
          this.waitForImport(response.body as BicamSnapshot);
          return;
        }
        const body = response.body;
        if (!body || !('areas' in body) || !body.snapshot.batchId) {
          this.loading = false;
          this.error = 'The map filters response was incomplete. Please try again.';
          return;
        }
        this.snapshot = body.snapshot;
        this.areas = body.areas;
        this.agencies = body.agencies;
        if (this.areaId && !this.areas.some(area => area.id === this.areaId)) {
          this.areaId = '';
          this.notice = 'A previously selected area is no longer available and was cleared.';
        }
        if (this.agencyId && !this.agencies.some(agency => agency.id === this.agencyId)) {
          this.agencyId = '';
          this.notice = 'A previously selected filter is no longer available and was cleared.';
        }
        this.loadPoints(false, restarted);
      },
      error: (error: unknown) => {
        this.filtersRequest = undefined;
        this.loading = false;
        this.setError(error);
      }
    });
  }

  private loadPoints(append = false, restarted = false, preserveCandidates = false): void {
    if (!this.map || !this.snapshot?.batchId) return;
    if (!append) {
      this.resetPoints(preserveCandidates);
      const bounds = this.map.getBounds();
      this.pageQuery = {
        south: Math.max(-90, bounds.getSouth()),
        north: Math.min(90, bounds.getNorth()),
        west: Math.max(-180, bounds.getWest()),
        east: Math.min(180, bounds.getEast()),
        q: this.q, areaId: this.areaId, agencyId: this.agencyId,
        batchId: this.snapshot.batchId
      };
    }
    if (!this.pageQuery) return;
    const query: BicamMapQuery = append
      ? { ...this.pageQuery, afterFactId: this.nextFactId!, afterLocationId: this.nextLocationId! }
      : this.pageQuery;
    this.pointsRequest?.unsubscribe();
    this.loading = true;
    this.error = '';
    this.pointsRequest = this.api.mapProjects(query).subscribe({
      next: response => {
        this.loading = false;
        if (response.status === 202 && response.body) {
          this.waitForImport(response.body as BicamSnapshot);
          return;
        }
        const body = response.body;
        if (!body || !('items' in body) || body.snapshot.batchId !== query.batchId ||
            (body.nextAfterFactId === null) !== (body.nextAfterLocationId === null)) {
          this.error = 'The map response was incomplete or changed unexpectedly. Please try again.';
          return;
        }
        const positions = this.validPositions(body.items);
        if (!positions) {
          this.error = 'The map response contained an invalid location. Please try again.';
          return;
        }
        this.snapshot = body.snapshot;
        this.points = append ? [...this.points, ...body.items] : body.items;
        body.items.forEach((point, index) => this.addMarker(point, positions[index], query.batchId));
        this.nextFactId = body.nextAfterFactId;
        this.nextLocationId = body.nextAfterLocationId;
        this.coverageNote = body.coverageNote;
        this.loaded = true;
      },
      error: (error: unknown) => {
        this.loading = false;
        if (error instanceof HttpErrorResponse && error.status === 409 && !restarted) {
          this.notice = 'The published snapshot changed. Map results have been restarted.';
          this.loadFilters(true);
          return;
        }
        if (error instanceof HttpErrorResponse && error.status === 409) {
          this.error = 'The snapshot changed again. Please try refreshing the map.';
        } else {
          this.setError(error);
        }
      }
    });
    if (!append && !preserveCandidates && this.showCandidates && !this.areaId && !this.agencyId) this.loadCandidates(false, restarted);
  }

  private loadCandidates(append = false, restarted = false): void {
    if (!this.showCandidates || !this.pageQuery || this.areaId || this.agencyId) return;
    const { q, batchId } = this.pageQuery;
    const query: BicamCandidateQuery = { q, batchId };
    if (append && this.nextCandidateId) query.afterId = this.nextCandidateId;
    this.candidateRequest?.unsubscribe();
    this.candidatesLoading = true;
    this.candidateError = '';
    this.candidateRequest = this.api.mapCandidates(query).subscribe({
      next: response => {
        this.candidatesLoading = false;
        if (response.status === 202 && response.body) {
          this.waitForImport(response.body as BicamSnapshot);
          return;
        }
        const body = response.body;
        if (!body || !('items' in body) || body.snapshot.batchId !== query.batchId) {
          this.candidateError = 'The suggestions response was incomplete or changed unexpectedly. Please try again.';
          return;
        }
        if (body.items.some(item => !Array.isArray(item.places) || item.places.some(place =>
            (place.latitude === null) !== (place.longitude === null)))) {
          this.candidateError = 'The suggestions response contained invalid location data. Please try again.';
          return;
        }
        const mapped = body.items.flatMap(candidate => candidate.places
          .filter((place): place is GazetteerPlace & { latitude: string; longitude: string } =>
            place.latitude !== null && place.longitude !== null)
          .map(place => ({ candidate, place })));
        const positions = this.validPositions(mapped.map(item => item.place));
        if (!positions) {
          this.candidateError = 'The suggestions response contained invalid location data. Please try again.';
          return;
        }
        this.snapshot = body.snapshot;
        this.candidates = append ? [...this.candidates, ...body.items] : body.items;
        this.candidateBatchId = query.batchId;
        this.candidateAttribution = body.attribution;
        mapped.forEach((item, index) => this.addCandidateMarker(item.candidate, item.place, positions[index], query.batchId));
        this.nextCandidateId = body.nextAfterId;
        this.candidateCoverageNote = body.coverageNote;
        this.candidatesLoaded = true;
        if (!append && this.focusPlaceSearch && this.map) {
          this.focusPlaceSearch = false;
          const searched = this.q.toLocaleLowerCase();
          const named = mapped.filter(item => item.place.name.toLocaleLowerCase()
            .replace(/^city of /, '').replace(/ city$/, '') === searched);
          const codes = new Set(named.map(item => item.place.code));
          if (codes.size === 1) {
            this.map.setView([Number(named[0].place.latitude), Number(named[0].place.longitude)], Math.max(this.map.getZoom(), 10));
          }
        }
      },
      error: (error: unknown) => {
        this.candidatesLoading = false;
        if (error instanceof HttpErrorResponse && error.status === 409 && !restarted) {
          this.notice = 'The published snapshot changed. Map results have been restarted.';
          this.loadFilters(true);
        } else if (error instanceof HttpErrorResponse && error.status === 503) {
          this.setError(error);
        } else {
          this.candidateError = error instanceof HttpErrorResponse && error.status === 409
            ? 'The snapshot changed again. Please refresh the map.'
            : 'Could not load unverified suggestions. Please try again.';
        }
      }
    });
  }

  private validPositions(items: { latitude: string; longitude: string }[]): (readonly [number, number])[] | null {
    const validCoordinate = (value: string): boolean =>
      typeof value === 'string' && /^-?(?:0|[1-9]\d*)(?:\.\d+)?(?:[eE][+-]?\d+)?$/.test(value);
    const positions = items.map(item => [Number(item.latitude), Number(item.longitude)] as const);
    if (items.some(item => !validCoordinate(item.latitude) || !validCoordinate(item.longitude)) ||
        positions.some(([lat, lng]) => !Number.isFinite(lat) || !Number.isFinite(lng) ||
        lat < -90 || lat > 90 || lng < -180 || lng > 180)) return null;
    return positions;
  }

  private setError(error: unknown): void {
    if (error instanceof HttpErrorResponse && error.status === 503) {
      this.resetPoints();
      this.loading = false;
      this.snapshot = { batchId: null, publishedAtUtc: null, lastCheckedAtUtc: null, state: 'Unavailable' };
      this.error = 'Map data is unavailable while the source cannot be refreshed. Please try again later.';
    } else {
      this.error = 'We could not load map data. Check your connection and try again.';
    }
  }

  private addMarker(point: BicamMapPoint, position: readonly [number, number], batchId: string): void {
    const marker = L.marker([position[0], position[1]], {
      icon: L.divIcon({ className: 'project-map-marker', html: '<span></span>', iconSize: [24, 24], iconAnchor: [12, 12] })
    });
    marker.bindPopup(this.createPopup(point.title, point.amountPhp, point.id, batchId, false), { maxWidth: 340, autoPan: false });
    marker.addTo(this.markers);
    marker.getElement()?.setAttribute('aria-label', point.title);
  }

  private addCandidateMarker(candidate: BicamMapCandidate, place: GazetteerPlace, position: readonly [number, number], batchId: string): void {
    const marker = L.marker([position[0], position[1]], {
      icon: L.divIcon({ className: 'candidate-map-marker', html: '<span></span>', iconSize: [24, 24], iconAnchor: [12, 12] })
    });
    const placeName = [place.name, place.province, place.region].filter(Boolean).join(', ');
    marker.bindPopup(this.createPopup(candidate.title, candidate.amountPhp, candidate.id, batchId, true, placeName), { maxWidth: 340, autoPan: false });
    marker.addTo(this.candidateMarkers);
    marker.getElement()?.setAttribute('aria-label', `Unverified suggestion: ${placeName} — ${candidate.title}`);
  }

  private createPopup(title: string, amount: string | null, id: string, batchId: string, unverified: boolean, place?: string): HTMLElement {
    const content = document.createElement('div');
    if (unverified) {
      const label = document.createElement('span');
      label.className = 'map-popup-label';
      label.textContent = 'Unverified suggestion';
      content.appendChild(label);
    }
    const heading = document.createElement('strong');
    heading.textContent = title;
    content.appendChild(heading);
    const location = document.createElement('p');
    location.textContent = place ? `Possible area: ${place}` : 'Address: Not available';
    content.appendChild(location);
    const allocation = document.createElement('p');
    allocation.textContent = `Reported allocation: ${formatAmount(amount)}`;
    content.appendChild(allocation);
    const action = document.createElement('button');
    action.type = 'button';
    action.className = 'map-popup-action';
    action.textContent = 'View project ↗';
    action.addEventListener('click', () => this.openRow(id, batchId, unverified));
    content.appendChild(action);
    return content;
  }
}
