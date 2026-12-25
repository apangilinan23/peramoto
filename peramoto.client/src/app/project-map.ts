import { HttpErrorResponse } from '@angular/common/http';
import { AfterViewInit, Component, ElementRef, OnDestroy, ViewChild } from '@angular/core';
import * as L from 'leaflet';
import { Subscription } from 'rxjs';
import {
  BicamApi, BicamMapArea, BicamMapPoint, BicamMapQuery, BicamSnapshot, formatAmount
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
  areaId = '';
  agencyId = '';
  loading = true;
  loaded = false;
  error = '';
  notice = '';
  coverageNote = '';
  nextFactId: string | null = null;
  nextLocationId: string | null = null;
  readonly formatAmount = formatAmount;
  private map?: L.Map;
  private markers = L.layerGroup();
  private markersById = new Map<string, L.Marker>();
  private filtersRequest?: Subscription;
  private pointsRequest?: Subscription;
  private retryTimer?: ReturnType<typeof setTimeout>;
  private moveTimer?: ReturnType<typeof setTimeout>;
  private pageQuery: BicamMapQuery | null = null;

  constructor(private api: BicamApi) {}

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
    this.map.fitBounds([[4, 116], [22, 127]]);
    this.map.on('moveend', () => {
      clearTimeout(this.moveTimer);
      this.resetPoints();
      this.loading = true;
      this.moveTimer = setTimeout(() => {
        if (this.snapshot?.batchId && !this.filtersRequest) this.loadPoints();
        else if (!this.filtersRequest) this.loadFilters();
      }, 250);
    });
    this.loadFilters();
  }

  ngOnDestroy(): void {
    clearTimeout(this.retryTimer);
    clearTimeout(this.moveTimer);
    this.filtersRequest?.unsubscribe();
    this.pointsRequest?.unsubscribe();
    this.map?.remove();
  }

  applyFilters(query: string, areaId: string, agencyId: string): void {
    this.q = query.trim().slice(0, 200);
    this.areaId = areaId;
    this.agencyId = agencyId;
    this.notice = '';
    clearTimeout(this.moveTimer);
    this.resetPoints();
    if (this.snapshot?.batchId && !this.filtersRequest) this.loadPoints();
    else if (!this.filtersRequest) this.loadFilters();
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
    this.markersById.get(`${point.id}:${point.locationId}`)?.openPopup();
  }

  private resetPoints(): void {
    this.pointsRequest?.unsubscribe();
    this.points = [];
    this.markers.clearLayers();
    this.markersById.clear();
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

  private loadPoints(append = false, restarted = false): void {
    if (!this.map || !this.snapshot?.batchId) return;
    if (!append) {
      this.resetPoints();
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
        const validCoordinate = (value: string): boolean =>
          typeof value === 'string' && /^-?(?:0|[1-9]\d*)(?:\.\d+)?(?:[eE][+-]?\d+)?$/.test(value);
        const positions = body.items.map(point => [Number(point.latitude), Number(point.longitude)] as const);
        if (body.items.some(point => !validCoordinate(point.latitude) || !validCoordinate(point.longitude)) ||
            positions.some(([lat, lng]) => !Number.isFinite(lat) || !Number.isFinite(lng) ||
            lat < -90 || lat > 90 || lng < -180 || lng > 180)) {
          this.error = 'The map response contained an invalid location. Please try again.';
          return;
        }
        this.snapshot = body.snapshot;
        this.points = append ? [...this.points, ...body.items] : body.items;
        body.items.forEach((point, index) => this.addMarker(point, positions[index]));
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
  }

  private setError(error: unknown): void {
    if (error instanceof HttpErrorResponse && error.status === 503) {
      this.resetPoints();
      this.snapshot = { batchId: null, publishedAtUtc: null, lastCheckedAtUtc: null, state: 'Unavailable' };
      this.error = 'Map data is unavailable while the source cannot be refreshed. Please try again later.';
    } else {
      this.error = 'We could not load map data. Check your connection and try again.';
    }
  }

  private addMarker(point: BicamMapPoint, position: readonly [number, number]): void {
    const marker = L.marker([position[0], position[1]], {
      title: point.title,
      alt: point.title,
      icon: L.divIcon({ className: 'project-map-marker', html: '<span></span>', iconSize: [24, 24], iconAnchor: [12, 12] })
    });
    const content = document.createElement('div');
    const title = document.createElement('strong');
    title.textContent = point.title;
    content.appendChild(title);
    const addLine = (label: string, value: string): void => {
      const line = document.createElement('p');
      const heading = document.createElement('b');
      heading.textContent = `${label}: `;
      line.append(heading, document.createTextNode(value));
      content.appendChild(line);
    };
    addLine('Reported allocation', `${formatAmount(point.amountPhp)} (${point.amountState})`);
    addLine('Agency', point.agencies.length ? point.agencies.map(agency => `${agency.name} (${agency.role})`).join('; ') : 'Not available');
    addLine('Allocation source', `BetterGov.PH (independent provider) · ${point.sourceRequestUri} · ${point.sourceRecordLocator}`);
    addLine('Location source', `${point.locationSourceName} (${point.locationSourceType}) · ${point.locationSourceUri} · ${point.locationRecordLocator}`);
    for (const agency of point.agencies) {
      addLine(`${agency.name} source`, `${agency.sourceRequestUri} · ${agency.sourceRecordLocator}`);
    }
    marker.bindPopup(content, { maxWidth: 340, autoPan: false });
    marker.addTo(this.markers);
    this.markersById.set(`${point.id}:${point.locationId}`, marker);
  }
}
