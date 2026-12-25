import { HttpClientTestingModule, HttpTestingController, TestRequest } from '@angular/common/http/testing';
import { ComponentFixture, fakeAsync, TestBed, tick } from '@angular/core/testing';
import * as L from 'leaflet';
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

describe('Project map', () => {
  let fixture: ComponentFixture<ProjectMap>;
  let component: ProjectMap;
  let http: HttpTestingController;

  const filtersRequest = (): TestRequest => http.expectOne('/api/v1/bicam/2027/map/filters');
  const pointsRequest = (): TestRequest => http.expectOne(request => request.url === '/api/v1/bicam/2027/map/projects');

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      declarations: [ProjectMap],
      imports: [HttpClientTestingModule]
    }).compileComponents();
    spyOn(L.TileLayer.prototype, 'getTileUrl').and.returnValue('data:image/gif;base64,R0lGODlhAQABAIAAAAAAAP///yH5BAEAAAAALAAAAAABAAEAAAIBRAA7');
    fixture = TestBed.createComponent(ProjectMap);
    component = fixture.componentInstance;
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    fixture.destroy();
    http.verify();
  });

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

  it('renders source fields and exact amounts as text rather than HTML in marker popups', () => {
    fixture.detectChanges();
    filtersRequest().flush(JSON.stringify(filters));
    pointsRequest().flush(JSON.stringify(page));
    component.openPoint(point);
    const popup: HTMLElement = fixture.nativeElement.querySelector('.leaflet-popup-content');
    expect(popup.textContent).toContain(point.title);
    expect(popup.textContent).toContain('₱123,456,789,012,345.67');
    expect(popup.textContent).toContain('Health (Lead)');
    expect(popup.textContent).toContain('Survey (Independent)');
    expect(popup.textContent).toContain('/data/rows/1');
    expect(popup.querySelector('img')).toBeNull();
  });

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
});
