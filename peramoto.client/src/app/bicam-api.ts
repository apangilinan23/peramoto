import { HttpClient, HttpParams, HttpResponse } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { map, Observable } from 'rxjs';

export interface BicamSnapshot {
  batchId: string | null;
  publishedAtUtc: string | null;
  lastCheckedAtUtc: string | null;
  state: 'Importing' | 'Unavailable' | 'Available' | 'Stale' | 'Refreshing';
}

export interface BicamOverview {
  snapshot: BicamSnapshot;
  attribution: string;
  sourceResponse: {
    meta: { notice?: string | null; source?: string | null };
    data: { title: string };
  };
}

export interface BicamProject {
  id: string;
  title: string;
  amountPhp: string | null;
  amountState: string;
  sourceRecordId: string | null;
  sourceRequestUri: string;
  sourceRecordLocator: string;
}

export interface BicamProjects {
  snapshot: BicamSnapshot;
  items: BicamProject[];
  nextAfterId: string | null;
}

export interface BicamProjectDetail {
  snapshot: BicamSnapshot;
  project: BicamProject;
  sourceRecord: Record<string, unknown>;
}

export interface BicamMapArea {
  id: string;
  name: string;
  areaType: string;
  parentAreaId: string | null;
}

export interface BicamMapAgency {
  id: string;
  name: string;
  role: string;
  sourceRequestUri: string;
  sourceRecordLocator: string;
}

export interface BicamMapPoint {
  id: string;
  locationId: string;
  title: string;
  latitude: string;
  longitude: string;
  amountPhp: string | null;
  amountState: string;
  sourceRequestUri: string;
  sourceRecordLocator: string;
  locationSourceName: string;
  locationSourceType: string;
  locationSourceUri: string;
  locationRecordLocator: string;
  agencies: BicamMapAgency[];
}

export interface BicamMapFilters {
  snapshot: BicamSnapshot;
  areas: BicamMapArea[];
  agencies: { id: string; name: string }[];
}

export interface BicamMapPage {
  snapshot: BicamSnapshot;
  items: BicamMapPoint[];
  nextAfterFactId: string | null;
  nextAfterLocationId: string | null;
  coverageNote: string;
}

export interface BicamMapQuery {
  south: number;
  north: number;
  west: number;
  east: number;
  q: string;
  areaId: string;
  agencyId: string;
  batchId: string;
  afterFactId?: string;
  afterLocationId?: string;
}

export interface GazetteerPlace {
  code: string;
  name: string;
  kind: string;
  province: string | null;
  region: string;
  latitude: string | null;
  longitude: string | null;
}

export interface BicamMapCandidate {
  id: string;
  title: string;
  amountPhp: string | null;
  amountState: string;
  sourceRequestUri: string;
  sourceRecordLocator: string;
  places: GazetteerPlace[];
}

export interface BicamMapCandidates {
  snapshot: BicamSnapshot;
  items: BicamMapCandidate[];
  nextAfterId: string | null;
  coverageNote: string;
  attribution: string;
}

export type BicamCandidateQuery = Pick<BicamMapQuery, 'q' | 'batchId'> & { afterId?: string };

// Convert JSON number tokens before parsing, including numbers in unstructured source data.
export function parsePreservingNumbers(text: string): unknown {
  let result = '';
  let inString = false;
  let escaped = false;
  for (let i = 0; i < text.length; i++) {
    const char = text[i];
    if (inString) {
      result += char;
      if (escaped) escaped = false;
      else if (char === '\\') escaped = true;
      else if (char === '"') inString = false;
    } else if (char === '"') {
      inString = true;
      result += char;
    } else if (char === '-' || (char >= '0' && char <= '9')) {
      const match = text.slice(i).match(/^-?(?:0|[1-9]\d*)(?:\.\d+)?(?:[eE][+-]?\d+)?/);
      if (!match) throw new SyntaxError('Invalid JSON number');
      result += JSON.stringify(match[0]);
      i += match[0].length - 1;
    } else {
      result += char;
    }
  }
  return JSON.parse(result) as unknown;
}

export function formatAmount(amount: string | null): string {
  if (amount === null) return 'Not available';
  const match = /^(-?)(\d+)(\.\d+)?$/.exec(amount);
  if (!match) return amount;
  return `₱${match[1]}${match[2].replace(/\B(?=(\d{3})+(?!\d))/g, ',')}${match[3] ?? ''}`;
}

export function sourceFields(record: Record<string, unknown>): { key: string; value: string }[] {
  return Object.entries(record).map(([key, value]) => ({
    key,
    value: value === null ? 'Not available' : typeof value === 'string' ? value : JSON.stringify(value)
  }));
}

@Injectable({ providedIn: 'root' })
export class BicamApi {
  private readonly base = '/api/v1/bicam/2027';
  constructor(private http: HttpClient) {}

  private get<T>(url: string, params = new HttpParams()): Observable<HttpResponse<T | BicamSnapshot>> {
    return this.http.get(url, { params, observe: 'response', responseType: 'text' }).pipe(
      map(response => response.clone({ body: parsePreservingNumbers(response.body ?? '') as T | BicamSnapshot }))
    );
  }

  overview(): Observable<HttpResponse<BicamOverview | BicamSnapshot>> {
    return this.get<BicamOverview>(this.base);
  }

  projects(query: string, afterId: string | null, batchId: string | null): Observable<HttpResponse<BicamProjects | BicamSnapshot>> {
    let params = new HttpParams().set('limit', '25');
    if (query) params = params.set('q', query);
    if (afterId && batchId) params = params.set('afterId', afterId).set('batchId', batchId);
    return this.get<BicamProjects>(`${this.base}/projects`, params);
  }

  project(id: string): Observable<HttpResponse<BicamProjectDetail | BicamSnapshot>> {
    return this.get<BicamProjectDetail>(`${this.base}/projects/${encodeURIComponent(id)}`);
  }

  mapFilters(): Observable<HttpResponse<BicamMapFilters | BicamSnapshot>> {
    return this.get<BicamMapFilters>(`${this.base}/map/filters`);
  }

  placeNames(query: string): Observable<HttpResponse<{ items: string[] } | BicamSnapshot>> {
    return this.get<{ items: string[] }>(`${this.base}/map/place-names`, new HttpParams().set('q', query));
  }

  mapProjects(query: BicamMapQuery): Observable<HttpResponse<BicamMapPage | BicamSnapshot>> {
    let params = new HttpParams()
      .set('south', query.south).set('north', query.north)
      .set('west', query.west).set('east', query.east)
      .set('limit', 100).set('batchId', query.batchId);
    if (query.q) params = params.set('q', query.q);
    if (query.areaId) params = params.set('areaId', query.areaId);
    if (query.agencyId) params = params.set('agencyId', query.agencyId);
    if (query.afterFactId && query.afterLocationId) {
      params = params.set('afterFactId', query.afterFactId).set('afterLocationId', query.afterLocationId);
    }
    return this.get<BicamMapPage>(`${this.base}/map/projects`, params);
  }

  mapCandidates(query: BicamCandidateQuery): Observable<HttpResponse<BicamMapCandidates | BicamSnapshot>> {
    let params = new HttpParams().set('limit', 30).set('batchId', query.batchId);
    if (query.q) params = params.set('q', query.q);
    if (query.afterId) params = params.set('afterId', query.afterId);
    return this.get<BicamMapCandidates>(`${this.base}/map/gazetteer`, params);
  }
}
