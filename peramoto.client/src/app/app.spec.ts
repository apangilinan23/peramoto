import { HttpClientTestingModule, HttpTestingController } from '@angular/common/http/testing';
import { ViewportScroller } from '@angular/common';
import { Component } from '@angular/core';
import { ComponentFixture, fakeAsync, TestBed, tick } from '@angular/core/testing';
import { Router } from '@angular/router';
import { RouterTestingModule } from '@angular/router/testing';
import { App } from './app';
import { formatAmount, parsePreservingNumbers } from './bicam-api';

const snapshot = { batchId: '9007199254740993', publishedAtUtc: null, lastCheckedAtUtc: null, state: 'Available' };
const overview = '{"snapshot":{"batchId":9007199254740993,"publishedAtUtc":null,"lastCheckedAtUtc":null,"state":"Available"},"attribution":"BetterGov.PH (independent provider)","sourceResponse":{"meta":{},"data":{"title":"FY2027 Bicam"}}}';
const project = { id: '10', title: 'Clinic', amountPhp: '0.00', amountState: 'Known', sourceRecordId: 'source', sourceRequestUri: 'https://example.test', sourceRecordLocator: '/data/rows/0' };

@Component({ selector: 'app-project-map', template: '', standalone: false })
class ProjectMapStub {}

describe('Bicam frontend', () => {
  let fixture: ComponentFixture<App>;
  let component: App;
  let http: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      declarations: [App, ProjectMapStub],
      imports: [HttpClientTestingModule, RouterTestingModule]
    }).compileComponents();
    fixture = TestBed.createComponent(App);
    component = fixture.componentInstance;
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    fixture.destroy();
    http.verify();
  });

  it('preserves numeric tokens in raw JSON and formats decimal strings without rounding', () => {
    const raw = parsePreservingNumbers('{"number":9007199254740993,"decimal":123456789012345.67,"quoted":"123 \\"4\\"","nested":[0,1e30]}') as Record<string, unknown>;
    expect(raw['number']).toBe('9007199254740993');
    expect(raw['decimal']).toBe('123456789012345.67');
    expect(raw['quoted']).toBe('123 "4"');
    expect(raw['nested']).toEqual(['0', '1e30']);
    expect(formatAmount('123456789012345.67')).toBe('₱123,456,789,012,345.67');
    expect(formatAmount('0.00')).toBe('₱0.00');
    expect(formatAmount(null)).toBe('Not available');
  });

  it('polls an importing snapshot and loads projects once it is published', fakeAsync(() => {
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('[role="progressbar"]')).not.toBeNull();
    http.expectOne('/api/v1/bicam/2027').flush('{"batchId":null,"publishedAtUtc":null,"lastCheckedAtUtc":null,"state":"Importing"}', { status: 202, statusText: 'Accepted' });
    expect(component.state.snapshot?.state).toBe('Importing');
    fixture.detectChanges();
    const progress = fixture.nativeElement.querySelector('[role="progressbar"]') as HTMLElement;
    expect(progress.getAttribute('aria-label')).toBe('Loading snapshot');
    expect(progress.hasAttribute('aria-valuenow')).toBeFalse();
    tick(5000);
    http.expectOne('/api/v1/bicam/2027').flush(overview);
    http.expectOne(request => request.url.endsWith('/projects')).flush(JSON.stringify({ snapshot, items: [], nextAfterId: null }));
    expect(component.state.overview?.sourceResponse.data.title).toBe('FY2027 Bicam');
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('[role="progressbar"]')).toBeNull();
  }));

  it('hides snapshot progress after a failed poll and shows it again on retry', fakeAsync(() => {
    fixture.detectChanges();
    http.expectOne('/api/v1/bicam/2027').flush(
      '{"batchId":null,"publishedAtUtc":null,"lastCheckedAtUtc":null,"state":"Importing"}',
      { status: 202, statusText: 'Accepted' }
    );
    tick(5000);
    http.expectOne('/api/v1/bicam/2027').flush('', { status: 500, statusText: 'Server Error' });
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('[role="progressbar"]')).toBeNull();
    expect(fixture.nativeElement.textContent).not.toContain('Importing the first snapshot');
    component.state.loadOverview();
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('[role="progressbar"]')).not.toBeNull();
    http.expectOne('/api/v1/bicam/2027').flush(overview);
    http.expectOne(request => request.url.endsWith('/projects')).flush(JSON.stringify({ snapshot, items: [], nextAfterId: null }));
  }));

  it('cancels the previous list request when the route query changes', () => {
    fixture.detectChanges();
    http.expectOne('/api/v1/bicam/2027').flush(overview);
    const previous = http.expectOne(request => request.url.endsWith('/projects'));
    component.state.setRoute('clinic', null, null, false);
    expect(previous.cancelled).toBeTrue();
    const current = http.expectOne(request => request.url.endsWith('/projects') && request.params.get('q') === 'clinic');
    current.flush(JSON.stringify({ snapshot, items: [], nextAfterId: null }));
    expect(component.state.listLoading).toBeFalse();
  });

  it('stops polling when the component and its page service are destroyed', fakeAsync(() => {
    fixture.detectChanges();
    http.expectOne('/api/v1/bicam/2027').flush(
      '{"batchId":null,"publishedAtUtc":null,"lastCheckedAtUtc":null,"state":"Importing"}',
      { status: 202, statusText: 'Accepted' }
    );
    fixture.destroy();
    tick(5000);
    expect(http.match('/api/v1/bicam/2027').length).toBe(0);
  }));

  it('shows an unavailable state and retries the overview', () => {
    fixture.detectChanges();
    http.expectOne('/api/v1/bicam/2027').flush('unavailable', { status: 503, statusText: 'Service Unavailable' });
    expect(component.state.snapshot?.state).toBe('Unavailable');
    expect(component.state.overviewError).toContain('unavailable');
    component.state.loadOverview();
    http.expectOne('/api/v1/bicam/2027').flush(overview);
    http.expectOne(request => request.url.endsWith('/projects')).flush('{"snapshot":{"batchId":9007199254740993,"publishedAtUtc":null,"lastCheckedAtUtc":null,"state":"Stale"},"items":[],"nextAfterId":null}');
    expect(component.state.snapshot?.state).toBe('Stale');
  });

  it('preserves search and exact snapshot ID for pagination and restarts after a conflict', () => {
    fixture.detectChanges();
    http.expectOne('/api/v1/bicam/2027').flush(overview);
    http.expectOne(request => request.url.endsWith('/projects')).flush('{"snapshot":{"batchId":9007199254740993,"publishedAtUtc":null,"lastCheckedAtUtc":null,"state":"Available"},"items":[],"nextAfterId":null}');
    component.state.query = 'clinic';
    component.state.loadProjects();
    http.expectOne(request => request.url.endsWith('/projects') && request.params.get('q') === 'clinic')
      .flush('{"snapshot":{"batchId":9007199254740993,"publishedAtUtc":null,"lastCheckedAtUtc":null,"state":"Available"},"items":[' + JSON.stringify(project) + '],"nextAfterId":"10"}');
    component.state.loadProjects(true);
    const next = http.expectOne(request => request.params.get('afterId') === '10');
    expect(next.request.params.get('batchId')).toBe('9007199254740993');
    expect(next.request.params.get('q')).toBe('clinic');
    next.flush('', { status: 409, statusText: 'Conflict' });
    const restarted = http.expectOne(request => request.url.endsWith('/projects') && !request.params.has('afterId'));
    expect(restarted.request.params.get('q')).toBe('clinic');
    restarted.flush('{"snapshot":{"batchId":9007199254740993,"publishedAtUtc":null,"lastCheckedAtUtc":null,"state":"Available"},"items":[],"nextAfterId":null}');
    expect(component.state.paginationNotice).toContain('changed');
    expect(component.state.projects.length).toBe(0);
  });

  it('explains that a missing detail row may belong to an older snapshot', () => {
    fixture.detectChanges();
    http.expectOne('/api/v1/bicam/2027').flush(overview);
    http.expectOne(request => request.url.endsWith('/projects')).flush('{"snapshot":{"batchId":9007199254740993,"publishedAtUtc":null,"lastCheckedAtUtc":null,"state":"Available"},"items":[],"nextAfterId":null}');
    component.state.projectId = '10';
    component.state.loadDetail();
    http.expectOne('/api/v1/bicam/2027/projects/10').flush('', { status: 404, statusText: 'Not Found' });
    expect(component.state.detailError).toContain('IDs can change');
  });

  it('renders freshness, exact zero and unknown values in project rows', () => {
    fixture.detectChanges();
    http.expectOne('/api/v1/bicam/2027').flush(overview);
    const unknown = { ...project, id: '11', title: 'Unknown amount', amountPhp: null, amountState: 'Unknown' };
    http.expectOne(request => request.url.endsWith('/projects')).flush(
      '{"snapshot":{"batchId":9007199254740993,"publishedAtUtc":null,"lastCheckedAtUtc":null,"state":"Refreshing"},"items":[' +
      JSON.stringify(project) + ',' + JSON.stringify(unknown) + '],"nextAfterId":null}'
    );
    fixture.detectChanges();
    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('A refresh is in progress');
    expect(text).toContain('₱0.00');
    expect(text).toContain('Not available');
    expect(text).toContain('Unknown amount');
  });

  it('hides source metadata and raw fields while preserving source data', () => {
    fixture.detectChanges();
    http.expectOne('/api/v1/bicam/2027').flush(overview);
    http.expectOne(request => request.url.endsWith('/projects')).flush(
      '{"snapshot":{"batchId":9007199254740993,"publishedAtUtc":null,"lastCheckedAtUtc":null,"state":"Available"},"items":[],"nextAfterId":null}'
    );
    component.state.projectId = '10';
    component.state.loadDetail();
    http.expectOne('/api/v1/bicam/2027/projects/10').flush(
      '{"snapshot":{"batchId":9007199254740993,"publishedAtUtc":null,"lastCheckedAtUtc":null,"state":"Available"},"project":' +
      JSON.stringify(project) + ',"sourceRecord":{"bicam_php":9007199254740993.25,"headings":["Technical heading"]}}'
    );
    fixture.detectChanges();
    expect(component.state.detail?.sourceRecord['bicam_php']).toBe('9007199254740993.25');
    expect(fixture.nativeElement.textContent).toContain('Clinic');
    expect(fixture.nativeElement.textContent).not.toContain('View available source fields');
    expect(fixture.nativeElement.textContent).not.toContain('9007199254740993.25');
    expect(fixture.nativeElement.textContent).toContain('No additional details were provided in this source row.');
    const metadata = fixture.nativeElement.querySelector('.detail-meta').textContent;
    expect(metadata).toContain(project.sourceRequestUri);
    expect(metadata).not.toContain(project.sourceRecordId);
    expect(metadata).not.toContain(project.sourceRecordLocator);
  });

  it('shows available source details without displaying other allocations or linking unsafe URLs', () => {
    fixture.detectChanges();
    http.expectOne('/api/v1/bicam/2027').flush(overview);
    http.expectOne(request => request.url.endsWith('/projects')).flush(
      '{"snapshot":{"batchId":9007199254740993,"publishedAtUtc":null,"lastCheckedAtUtc":null,"state":"Available"},"items":[],"nextAfterId":null}'
    );
    component.state.projectId = '10';
    component.state.loadDetail();
    http.expectOne('/api/v1/bicam/2027/projects/10').flush(
      '{"snapshot":{"batchId":9007199254740993,"publishedAtUtc":null,"lastCheckedAtUtc":null,"state":"Available"},"project":' +
      JSON.stringify(project) + ',"sourceRecord":{"agency":"Agriculture","region":"Region I","headings":["Farm-to-market roads"],' +
      '"house_php":5000000,"nep_php":9007199254740993.25,"senate_php":0,"senate_status_label":"Removed",' +
      '"bicam_move_label":"Restored","pdf_pages":{"house":"https://example.test/house#page=1","senate":"javascript:alert(1)"}}}'
    );
    fixture.detectChanges();
    const text = fixture.nativeElement.querySelector('.project-source-details').textContent as string;
    expect(text).not.toContain('Farm-to-market roads');
    expect(text).not.toContain('SOURCE HEADINGS');
    expect(text).toContain('Agriculture');
    expect(text).toContain('Region I');
    expect(text).toContain('Removed');
    expect(text).toContain('Restored');
    expect(text).not.toContain('NEP ALLOCATION');
    expect(text).not.toContain('HOUSE ALLOCATION');
    expect(text).not.toContain('SENATE ALLOCATION');
    expect(text).not.toContain('₱9,007,199,254,740,993.25');
    expect(text).not.toContain('₱5,000,000');
    const links = fixture.nativeElement.querySelectorAll('.source-documents a') as NodeListOf<HTMLAnchorElement>;
    expect(links.length).toBe(1);
    expect(links[0].href).toBe('https://example.test/house#page=1');
  });

  it('scrolls to the details heading after the requested row renders', fakeAsync(() => {
    fixture.detectChanges();
    http.expectOne('/api/v1/bicam/2027').flush(overview);
    http.expectOne(request => request.url.endsWith('/projects')).flush(
      '{"snapshot":{"batchId":9007199254740993,"publishedAtUtc":null,"lastCheckedAtUtc":null,"state":"Available"},"items":[],"nextAfterId":null}'
    );
    const scroll = spyOn(TestBed.inject(ViewportScroller), 'scrollToAnchor');
    void TestBed.inject(Router).navigateByUrl('/?project=10&batchId=9007199254740993#project-details');
    tick();
    http.expectOne('/api/v1/bicam/2027/projects/10').flush(JSON.stringify({ snapshot, project, sourceRecord: {} }));
    fixture.detectChanges();
    tick();
    expect(fixture.nativeElement.querySelector('#project-details').textContent).toContain('The details');
    expect(fixture.nativeElement.querySelector('.detail-card').textContent).toContain('Clinic');
    expect(scroll).toHaveBeenCalledWith('project-details');
  }));

  it('labels map suggestions and refuses a detail from a different snapshot', fakeAsync(() => {
    fixture.detectChanges();
    http.expectOne('/api/v1/bicam/2027').flush(overview);
    http.expectOne(request => request.url.endsWith('/projects')).flush(
      '{"snapshot":{"batchId":9007199254740993,"publishedAtUtc":null,"lastCheckedAtUtc":null,"state":"Available"},"items":[],"nextAfterId":null}'
    );
    void TestBed.inject(Router).navigateByUrl('/?project=10&batchId=9007199254740993&from=unverified');
    tick();
    http.expectOne('/api/v1/bicam/2027/projects/10').flush(JSON.stringify({
      snapshot: { ...snapshot, batchId: '9007199254740994' }, project, sourceRecord: {}
    }));
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Unverified suggestion');
    expect(component.state.detailError).toContain('snapshot changed');
    expect(component.state.detail).toBeNull();
  }));

  it('navigates from the Bicam header to the project list and scrolls there', fakeAsync(() => {
    fixture.detectChanges();
    http.expectOne('/api/v1/bicam/2027').flush(overview);
    http.expectOne(request => request.url.endsWith('/projects')).flush(
      '{"snapshot":{"batchId":9007199254740993,"publishedAtUtc":null,"lastCheckedAtUtc":null,"state":"Available"},"items":[],"nextAfterId":null}'
    );
    component.state.query = 'clinic';
    const navigate = spyOn(TestBed.inject(Router), 'navigate').and.resolveTo(true);
    const scroll = spyOn(TestBed.inject(ViewportScroller), 'scrollToAnchor');
    const link: HTMLAnchorElement = fixture.nativeElement.querySelector('.nav-active');
    link.click();
    expect(navigate).toHaveBeenCalledWith(['/'], { queryParams: { q: 'clinic' }, fragment: 'projects' });
    tick();
    expect(scroll).toHaveBeenCalledWith('projects');
  }));

  it('still scrolls when the Bicam list is already selected', fakeAsync(() => {
    fixture.detectChanges();
    http.expectOne('/api/v1/bicam/2027').flush(overview);
    http.expectOne(request => request.url.endsWith('/projects')).flush(
      '{"snapshot":{"batchId":9007199254740993,"publishedAtUtc":null,"lastCheckedAtUtc":null,"state":"Available"},"items":[],"nextAfterId":null}'
    );
    spyOn(TestBed.inject(Router), 'navigate').and.resolveTo(false);
    const scroll = spyOn(TestBed.inject(ViewportScroller), 'scrollToAnchor');
    const link: HTMLAnchorElement = fixture.nativeElement.querySelector('.nav-active');
    link.click();
    tick();
    expect(scroll).toHaveBeenCalledWith('projects');
  }));
});
