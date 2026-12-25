import { HttpClientTestingModule, HttpTestingController, TestRequest } from '@angular/common/http/testing';
import { ViewportScroller } from '@angular/common';
import { ComponentFixture, fakeAsync, TestBed, tick } from '@angular/core/testing';
import { Router } from '@angular/router';
import { RouterTestingModule } from '@angular/router/testing';
import * as L from 'leaflet';
import { BicamMapCandidate } from './bicam-api';
import { ProjectMap } from './project-map';

const snapshot = { batchId: '9007199254740993', publishedAtUtc: null, lastCheckedAtUtc: null, state: 'Available' };
const filters = { snapshot, areas: [{ id: '2', name: 'Luzon', areaType: 'Region', parentAreaId: null }], agencies: [{ id: '3', name: 'Health' }] };
const point = {
  id: '11', locationId: '22', title: '<img src=x onerror=alert(1)>',
  latitude: '14.5', longitude: '121.1', amountPhp: '123456789012345.67', amountState: 'Known',
  sourceRequestUri: 'https://example.test/data', sourceRecordLocator: '/data/rows/1',
  locationSourceName: 'Survey', locationSourceType: 'Independent', locationSourceUri: 'https://example.test/location',
  locationRecordLocator: '/location/1', agencies: [{ id: '3', name: 'Health', role: 'Lead', sourceRequestUri: 'https://example.test/agency', sourceRecordLocator: '/agency/1' }]
};
const page = { snapshot, items: [point], nextAfterFactId: '11', nextAfterLocationId: '22', coverageNote: 'Geographic allocation totals are unavailable.' };
const candidate: BicamMapCandidate = {
  id: '33', title: '<img src=x onerror=alert(1)>', amountPhp: '0.00', amountState: 'Known',
  sourceRequestUri: 'https://example.test/data', sourceRecordLocator: '/data/rows/2',
  places: [
    { code: '1', name: 'Baguio', kind: 'city', province: null, region: 'CAR', latitude: '14.5', longitude: '121.1' },
    { code: '2', name: 'Benguet', kind: 'province', province: null, region: 'CAR', latitude: null, longitude: null }
  ]
};
const candidatePage = {
  snapshot, items: [candidate], nextAfterId: '33',
  coverageNote: 'Unverified place-name matches.', attribution: 'Philippine Statistics Authority'
};

describe('Project map', () => {
  let fixture: ComponentFixture<ProjectMap>;
  let component: ProjectMap;
  let http: HttpTestingController;

  const filtersRequest = (): TestRequest => http.expectOne('/api/v1/bicam/2027/map/filters');
  const pointsRequest = (): TestRequest => http.expectOne(request => request.url === '/api/v1/bicam/2027/map/projects');
  const candidatesRequest = (): TestRequest => http.expectOne(request => request.url === '/api/v1/bicam/2027/map/gazetteer');
  const placeNamesRequest = (): TestRequest => http.expectOne(request => request.url === '/api/v1/bicam/2027/map/place-names');

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      declarations: [ProjectMap],
      imports: [HttpClientTestingModule, RouterTestingModule]
    }).compileComponents();
    spyOn(L.TileLayer.prototype, 'getTileUrl').and.returnValue('data:image/gif;base64,R0lGODlhAQABAIAAAAAAAP///yH5BAEAAAAALAAAAAABAAEAAAIBRAA7');
    fixture = TestBed.createComponent(ProjectMap);
    component = fixture.componentInstance;
    component.showCandidates = false;
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    fixture.destroy();
    http.verify();
  });

  it('cancels outdated place suggestions and applies a keyboard-selected title search', fakeAsync(() => {
    fixture.detectChanges();
    filtersRequest().flush(JSON.stringify(filters));
    pointsRequest().flush(JSON.stringify({ ...page, items: [], nextAfterFactId: null, nextAfterLocationId: null }));
    const input: HTMLInputElement = fixture.nativeElement.querySelector('#map-search');
    input.dispatchEvent(new Event('focus'));
    input.value = 'ba';
    input.dispatchEvent(new Event('input'));
    tick(250);
    const outdated = placeNamesRequest();
    expect(outdated.request.params.get('q')).toBe('ba');
    input.value = 'bag';
    input.dispatchEvent(new Event('input'));
    expect(outdated.cancelled).toBeTrue();
    tick(250);
    placeNamesRequest().flush(JSON.stringify({ items: ['Baguio', 'Bagumbayan'] }));
    fixture.detectChanges();
    expect(input.getAttribute('aria-expanded')).toBe('true');
    input.dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowDown' }));
    input.dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter' }));
    fixture.detectChanges();
    expect(input.value).toBe('Baguio');
    fixture.nativeElement.querySelector('form').dispatchEvent(new Event('submit', { cancelable: true }));
    const search = pointsRequest();
    expect(search.request.params.get('q')).toBe('Baguio');
    search.flush(JSON.stringify({ ...page, items: [], nextAfterFactId: null, nextAfterLocationId: null }));
  }));

  it('shows empty and unavailable place suggestions without blocking manual searches', fakeAsync(() => {
    fixture.detectChanges();
    filtersRequest().flush(JSON.stringify(filters));
    pointsRequest().flush(JSON.stringify({ ...page, items: [], nextAfterFactId: null, nextAfterLocationId: null }));
    const input: HTMLInputElement = fixture.nativeElement.querySelector('#map-search');
    input.dispatchEvent(new Event('focus'));
    input.value = 'zz';
    input.dispatchEvent(new Event('input'));
    tick(250);
    placeNamesRequest().flush(JSON.stringify({ items: [] }));
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('No place suggestions');
    input.value = 'clinic';
    input.dispatchEvent(new Event('input'));
    tick(250);
    placeNamesRequest().flush('', { status: 503, statusText: 'Unavailable' });
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Place suggestions are unavailable');
    fixture.nativeElement.querySelector('form').dispatchEvent(new Event('submit', { cancelable: true }));
    const search = pointsRequest();
    expect(search.request.params.get('q')).toBe('clinic');
    search.flush(JSON.stringify({ ...page, items: [], nextAfterFactId: null, nextAfterLocationId: null }));
  }));

  it('uses the same bounds, filters and exact batch ID for both pagination cursors and restarts on conflict', () => {
    fixture.detectChanges();
    filtersRequest().flush(JSON.stringify(filters));
    pointsRequest().flush(JSON.stringify({ ...page, items: [], nextAfterFactId: null, nextAfterLocationId: null }));
    component.applyFilters('clinic', '2', '3');
    const first = pointsRequest();
    const firstParams = first.request.params;
    expect(firstParams.get('batchId')).toBe('9007199254740993');
    expect(firstParams.get('limit')).toBe('100');
    first.flush(JSON.stringify(page));
    component.loadMore();
    const next = pointsRequest();
    for (const key of ['south', 'north', 'west', 'east', 'q', 'areaId', 'agencyId', 'batchId']) {
      expect(next.request.params.get(key)).toBe(firstParams.get(key));
    }
    expect(next.request.params.get('afterFactId')).toBe('11');
    expect(next.request.params.get('afterLocationId')).toBe('22');
    next.flush('', { status: 409, statusText: 'Conflict' });
    expect(component.points.length).toBe(0);
    filtersRequest().flush(JSON.stringify({ ...filters, snapshot: { ...snapshot, batchId: '9007199254740994' } }));
    const restart = pointsRequest();
    expect(restart.request.params.get('batchId')).toBe('9007199254740994');
    expect(restart.request.params.get('q')).toBe('clinic');
    expect(restart.request.params.get('areaId')).toBe('2');
    expect(restart.request.params.has('afterFactId')).toBeFalse();
    restart.flush(JSON.stringify({ ...page, snapshot: { ...snapshot, batchId: '9007199254740994' }, items: [], nextAfterFactId: null, nextAfterLocationId: null }));
    expect(component.notice).toContain('snapshot changed');
  });

  it('opens a verified pin popup with a link to its snapshot row', fakeAsync(() => {
    fixture.detectChanges();
    filtersRequest().flush(JSON.stringify(filters));
    pointsRequest().flush(JSON.stringify(page));
    const navigate = spyOn(TestBed.inject(Router), 'navigate').and.resolveTo(true);
    const scroll = spyOn(TestBed.inject(ViewportScroller), 'scrollToAnchor');
    const marker: HTMLElement = fixture.nativeElement.querySelector('.project-map-marker');
    expect(marker.hasAttribute('title')).toBeFalse();
    expect(marker.getAttribute('aria-label')).toBe(point.title);
    marker.click();
    const popup: HTMLElement = fixture.nativeElement.querySelector('.leaflet-popup-content');
    expect(popup.textContent).toContain(point.title);
    expect(popup.textContent).toContain('₱123,456,789,012,345.67');
    expect(popup.textContent).toContain('Address: Not available');
    expect(popup.querySelector('img')).toBeNull();
    expect(navigate).not.toHaveBeenCalled();
    popup.querySelector<HTMLButtonElement>('.map-popup-action')!.click();
    expect(navigate).toHaveBeenCalledWith(['/'], {
      queryParams: { project: '11', batchId: snapshot.batchId, from: null },
      queryParamsHandling: 'merge', fragment: 'project-details'
    });
    tick();
    expect(scroll).toHaveBeenCalledWith('project-details');
  }));

  it('polls importing responses and displays unavailable, stale and empty states', fakeAsync(() => {
    fixture.detectChanges();
    filtersRequest().flush(JSON.stringify({ batchId: null, publishedAtUtc: null, lastCheckedAtUtc: null, state: 'Importing' }), { status: 202, statusText: 'Accepted' });
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Importing the first snapshot');
    tick(5000);
    filtersRequest().flush('', { status: 503, statusText: 'Unavailable' });
    expect(component.error).toContain('unavailable');
    component.retry();
    filtersRequest().flush(JSON.stringify({ ...filters, snapshot: { ...snapshot, state: 'Stale' } }));
    pointsRequest().flush(JSON.stringify({ ...page, snapshot: { ...snapshot, state: 'Stale' }, items: [], nextAfterFactId: null, nextAfterLocationId: null }));
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('may be out of date');
    expect(fixture.nativeElement.textContent).toContain('No verified project locations');
  }));

  it('clears prior points and cancels an outdated request when filters change', () => {
    fixture.detectChanges();
    filtersRequest().flush(JSON.stringify(filters));
    pointsRequest().flush(JSON.stringify(page));
    component.applyFilters('first', '', '');
    const outdated = pointsRequest();
    component.applyFilters('second', '', '');
    expect(outdated.cancelled).toBeTrue();
    expect(component.points.length).toBe(0);
    const current = pointsRequest();
    expect(current.request.params.get('q')).toBe('second');
    current.flush(JSON.stringify({ ...page, items: [], nextAfterFactId: null, nextAfterLocationId: null }));
  });

  it('rejects invalid coordinates instead of placing a fabricated marker', () => {
    fixture.detectChanges();
    filtersRequest().flush(JSON.stringify(filters));
    pointsRequest().flush(JSON.stringify({ ...page, items: [{ ...point, latitude: null }] }));
    expect(component.points.length).toBe(0);
    expect(component.error).toContain('invalid location');
  });

  it('loads the default-visible local place layer with the snapshot', () => {
    component.showCandidates = true;
    fixture.detectChanges();
    filtersRequest().flush(JSON.stringify(filters));
    pointsRequest().flush(JSON.stringify({ ...page, items: [], nextAfterFactId: null, nextAfterLocationId: null }));
    candidatesRequest().flush(JSON.stringify(candidatePage));
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('administrative reference points, not project sites');
    expect(component.candidates.length).toBe(1);
  });

  it('paginates candidates with the same snapshot and query and restarts on conflict', () => {
    fixture.detectChanges();
    filtersRequest().flush(JSON.stringify(filters));
    pointsRequest().flush(JSON.stringify({ ...page, items: [], nextAfterFactId: null, nextAfterLocationId: null }));
    http.expectNone(request => request.url.endsWith('/map/gazetteer'));
    component.applyFilters('road', '', '');
    pointsRequest().flush(JSON.stringify({ ...page, items: [], nextAfterFactId: null, nextAfterLocationId: null }));
    component.toggleCandidates(true);
    const first = candidatesRequest();
    expect(first.request.params.get('batchId')).toBe('9007199254740993');
    expect(first.request.params.get('q')).toBe('road');
    first.flush(JSON.stringify(candidatePage));
    component.loadMoreCandidates();
    const next = candidatesRequest();
    for (const key of ['q', 'batchId']) {
      expect(next.request.params.get(key)).toBe(first.request.params.get(key));
    }
    expect(next.request.params.get('afterId')).toBe('33');
    expect(next.request.params.has('south')).toBeFalse();
    next.flush('', { status: 409, statusText: 'Conflict' });
    expect(component.candidates.length).toBe(0);
    filtersRequest().flush(JSON.stringify({ ...filters, snapshot: { ...snapshot, batchId: '9007199254740994' } }));
    pointsRequest().flush(JSON.stringify({ ...page, snapshot: { ...snapshot, batchId: '9007199254740994' }, items: [], nextAfterFactId: null, nextAfterLocationId: null }));
    const restarted = candidatesRequest();
    expect(restarted.request.params.get('batchId')).toBe('9007199254740994');
    expect(restarted.request.params.get('q')).toBe('road');
    expect(restarted.request.params.has('afterId')).toBeFalse();
    restarted.flush(JSON.stringify({ ...candidatePage, snapshot: { ...snapshot, batchId: '9007199254740994' }, items: [], nextAfterId: null }));
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('No place-name matches found');
  });

  it('centers a unique city search and keeps suggestions when the viewport changes', fakeAsync(() => {
    fixture.detectChanges();
    filtersRequest().flush(JSON.stringify(filters));
    pointsRequest().flush(JSON.stringify({ ...page, items: [], nextAfterFactId: null, nextAfterLocationId: null }));
    component.applyFilters('baguio', '', '');
    pointsRequest().flush(JSON.stringify({ ...page, items: [], nextAfterFactId: null, nextAfterLocationId: null }));
    const setView = spyOn(L.Map.prototype, 'setView').and.callThrough();
    component.toggleCandidates(true);
    candidatesRequest().flush(JSON.stringify(candidatePage));
    expect(setView).toHaveBeenCalledWith([14.5, 121.1], jasmine.any(Number));
    expect(component.candidates.length).toBe(1);
    tick(250);
    pointsRequest().flush(JSON.stringify({ ...page, items: [], nextAfterFactId: null, nextAfterLocationId: null }));
    http.expectNone(request => request.url.endsWith('/map/gazetteer'));
    expect(component.candidates.length).toBe(1);
  }));

  it('does not automatically center an ambiguous city name', () => {
    fixture.detectChanges();
    filtersRequest().flush(JSON.stringify(filters));
    pointsRequest().flush(JSON.stringify({ ...page, items: [], nextAfterFactId: null, nextAfterLocationId: null }));
    component.applyFilters('baguio', '', '');
    pointsRequest().flush(JSON.stringify({ ...page, items: [], nextAfterFactId: null, nextAfterLocationId: null }));
    const setView = spyOn(L.Map.prototype, 'setView').and.callThrough();
    component.toggleCandidates(true);
    const ambiguous = { ...candidate, places: [candidate.places[0], { ...candidate.places[0], code: 'different' }] };
    candidatesRequest().flush(JSON.stringify({ ...candidatePage, items: [ambiguous] }));
    expect(setView).not.toHaveBeenCalled();
  });

  it('opens a short unverified popup with a link to the correct snapshot row', fakeAsync(() => {
    fixture.detectChanges();
    filtersRequest().flush(JSON.stringify(filters));
    pointsRequest().flush(JSON.stringify({ ...page, items: [], nextAfterFactId: null, nextAfterLocationId: null }));
    component.toggleCandidates(true);
    candidatesRequest().flush(JSON.stringify(candidatePage));
    const navigate = spyOn(TestBed.inject(Router), 'navigate').and.resolveTo(true);
    const scroll = spyOn(TestBed.inject(ViewportScroller), 'scrollToAnchor');
    const marker: HTMLElement = fixture.nativeElement.querySelector('.candidate-map-marker');
    expect(marker.hasAttribute('title')).toBeFalse();
    expect(marker.getAttribute('aria-label')).toContain('Unverified suggestion: Baguio, CAR');
    marker.click();
    const popup: HTMLElement = fixture.nativeElement.querySelector('.leaflet-popup-content');
    expect(popup.textContent).toContain('Unverified suggestion');
    expect(popup.textContent).toContain('Possible area: Baguio, CAR');
    expect(popup.textContent).toContain('₱0.00');
    expect(popup.textContent).not.toContain('Warning:');
    expect(popup.querySelector('img')).toBeNull();
    expect(navigate).not.toHaveBeenCalled();
    popup.querySelector<HTMLButtonElement>('.map-popup-action')!.click();
    expect(navigate).toHaveBeenCalledWith(['/'], {
      queryParams: { project: '33', batchId: snapshot.batchId, from: 'unverified' },
      queryParamsHandling: 'merge', fragment: 'project-details'
    });
    tick();
    expect(scroll).toHaveBeenCalledWith('project-details');
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Benguet (CAR) (no map point)');
    component.openCandidate(candidate);
    expect(navigate).toHaveBeenCalledTimes(2);
    tick();
  }));

  it('hides candidates when filters unsupported by the candidate endpoint are applied', () => {
    fixture.detectChanges();
    filtersRequest().flush(JSON.stringify(filters));
    pointsRequest().flush(JSON.stringify({ ...page, items: [], nextAfterFactId: null, nextAfterLocationId: null }));
    component.toggleCandidates(true);
    candidatesRequest().flush(JSON.stringify(candidatePage));
    component.applyFilters('', '2', '');
    pointsRequest().flush(JSON.stringify({ ...page, items: [], nextAfterFactId: null, nextAfterLocationId: null }));
    http.expectNone(request => request.url.endsWith('/map/gazetteer'));
    expect(component.candidates.length).toBe(0);
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Suggestions are hidden');
  });

  it('removes candidates and cancels pending requests when the layer is switched off', () => {
    fixture.detectChanges();
    filtersRequest().flush(JSON.stringify(filters));
    pointsRequest().flush(JSON.stringify({ ...page, items: [], nextAfterFactId: null, nextAfterLocationId: null }));
    component.toggleCandidates(true);
    const pending = candidatesRequest();
    component.toggleCandidates(false);
    expect(pending.cancelled).toBeTrue();
    expect(component.candidates.length).toBe(0);
  });

  it('handles an importing candidates response followed by unavailable data', fakeAsync(() => {
    fixture.detectChanges();
    filtersRequest().flush(JSON.stringify(filters));
    pointsRequest().flush(JSON.stringify({ ...page, items: [], nextAfterFactId: null, nextAfterLocationId: null }));
    component.toggleCandidates(true);
    candidatesRequest().flush(JSON.stringify({ batchId: null, publishedAtUtc: null, lastCheckedAtUtc: null, state: 'Importing' }), { status: 202, statusText: 'Accepted' });
    expect(component.snapshot?.state).toBe('Importing');
    tick(5000);
    filtersRequest().flush('', { status: 503, statusText: 'Unavailable' });
    expect(component.snapshot?.state).toBe('Unavailable');
    expect(component.error).toContain('unavailable');
  }));
});
