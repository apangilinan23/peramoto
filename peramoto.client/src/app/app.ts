import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnDestroy, OnInit } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { Subscription } from 'rxjs';
import {
  BicamApi, BicamOverview, BicamProject, BicamProjectDetail, BicamSnapshot,
  formatAmount, sourceFields
} from './bicam-api';

@Component({
  selector: 'app-root',
  templateUrl: './app.html',
  standalone: false,
  styleUrl: './app.css'
})
export class App implements OnInit, OnDestroy {
  overview: BicamOverview | null = null;
  snapshot: BicamSnapshot | null = null;
  projects: BicamProject[] = [];
  detail: BicamProjectDetail | null = null;
  query = '';
  projectId: string | null = null;
  nextAfterId: string | null = null;
  listBatchId: string | null = null;
  overviewLoading = true;
  listLoading = false;
  detailLoading = false;
  overviewError = '';
  listError = '';
  detailError = '';
  paginationNotice = '';
  readonly formatAmount = formatAmount;
  readonly sourceFields = sourceFields;
  private routeSubscription?: Subscription;
  private overviewRequest?: Subscription;
  private listRequest?: Subscription;
  private detailRequest?: Subscription;
  private retryTimer?: ReturnType<typeof setTimeout>;
  private listLoaded = false;

  constructor(private api: BicamApi, private route: ActivatedRoute, private router: Router) {}

  ngOnInit(): void {
    this.routeSubscription = this.route.queryParamMap.subscribe(params => {
      const query = (params.get('q') ?? '').slice(0, 200);
      const projectId = params.get('project');
      const queryChanged = query !== this.query;
      const projectChanged = projectId !== this.projectId;
      this.query = query;
      this.projectId = projectId;
      if (queryChanged) {
        this.listRequest?.unsubscribe();
        this.projects = [];
        this.listLoaded = false;
        this.nextAfterId = null;
        this.listBatchId = null;
        this.listLoading = false;
        this.listError = '';
        this.paginationNotice = '';
      }
      if (projectChanged) {
        this.detailRequest?.unsubscribe();
        this.detail = null;
        this.detailError = '';
        this.detailLoading = false;
      }
      if (this.overview) {
        if (projectId && (projectChanged || !this.detail)) this.loadDetail();
        if (!projectId && !this.listLoaded && !this.listLoading) this.loadProjects();
      }
    });
    this.loadOverview();
  }

  ngOnDestroy(): void {
    this.routeSubscription?.unsubscribe();
    this.overviewRequest?.unsubscribe();
    this.listRequest?.unsubscribe();
    this.detailRequest?.unsubscribe();
    clearTimeout(this.retryTimer);
  }

  loadOverview(): void {
    clearTimeout(this.retryTimer);
    this.overviewRequest?.unsubscribe();
    this.overviewLoading = true;
    this.overviewError = '';
    this.overviewRequest = this.api.overview().subscribe({
      next: response => {
        this.overviewLoading = false;
        if (response.status === 202) {
          this.snapshot = response.body as BicamSnapshot;
          this.retryTimer = setTimeout(() => this.loadOverview(), 5000);
          return;
        }
        const overview = response.body as BicamOverview;
        const previousBatch = this.overview?.snapshot.batchId;
        this.overview = overview;
        this.snapshot = overview.snapshot;
        if (previousBatch && previousBatch !== overview.snapshot.batchId) {
          this.listRequest?.unsubscribe();
          this.detailRequest?.unsubscribe();
          this.projects = [];
          this.listLoaded = false;
          this.listLoading = false;
          this.listBatchId = null;
          this.nextAfterId = null;
          this.detail = null;
          this.detailLoading = false;
          this.paginationNotice = 'The published snapshot changed. The project list has been restarted.';
        }
        if (this.projectId && !this.detail && !this.detailLoading) this.loadDetail();
        if (!this.projectId && !this.listLoaded && !this.listLoading) this.loadProjects();
      },
      error: (error: HttpErrorResponse) => {
        this.overviewLoading = false;
        if (error.status === 503) {
          this.snapshot = { batchId: null, publishedAtUtc: null, lastCheckedAtUtc: null, state: 'Unavailable' };
          this.overviewError = 'The data source is currently unavailable. Please try again later.';
        } else {
          this.overviewError = 'We could not load the Bicam overview. Check your connection and try again.';
        }
      }
    });
  }

  search(value: string): void {
    const q = value.trim().slice(0, 200);
    if (q === this.query && !this.projectId) {
      this.loadProjects();
      return;
    }
    void this.router.navigate([], { queryParams: { q: q || null } });
  }

  loadProjects(append = false): void {
    if (append && (!this.nextAfterId || !this.listBatchId)) return;
    this.listRequest?.unsubscribe();
    this.listLoading = true;
    this.listError = '';
    if (!append) {
      this.projects = [];
      this.nextAfterId = null;
      this.listBatchId = null;
      this.listLoaded = false;
    }
    this.listRequest = this.api.projects(this.query, append ? this.nextAfterId : null, append ? this.listBatchId : null)
      .subscribe({
        next: response => {
          this.listLoading = false;
          if (response.status === 202) {
            this.snapshot = response.body as BicamSnapshot;
            this.overview = null;
            this.projects = [];
            this.listLoaded = false;
            this.listBatchId = null;
            this.nextAfterId = null;
            this.loadOverview();
            return;
          }
          const page = response.body;
          if (page && 'items' in page) {
            this.snapshot = page.snapshot;
            this.projects = append ? [...this.projects, ...page.items] : page.items;
            this.nextAfterId = page.nextAfterId;
            this.listBatchId = page.snapshot.batchId;
            this.listLoaded = true;
            if (this.overview?.snapshot.batchId !== page.snapshot.batchId) this.loadOverview();
          }
        },
        error: (error: HttpErrorResponse) => {
          this.listLoading = false;
          if (error.status === 409 && append) {
            this.paginationNotice = 'The published snapshot changed. Showing results from the beginning.';
            this.loadProjects();
            return;
          }
          this.listError = error.status === 503
            ? 'The data source is currently unavailable. Please try again later.'
            : 'We could not load projects. Please try again.';
        }
      });
  }

  loadDetail(): void {
    if (!this.projectId || !/^[1-9]\d*$/.test(this.projectId)) {
      this.detailError = 'This project link is invalid.';
      return;
    }
    this.detailRequest?.unsubscribe();
    this.detailLoading = true;
    this.detailError = '';
    this.detailRequest = this.api.project(this.projectId).subscribe({
      next: response => {
        this.detailLoading = false;
        if (response.status === 202) {
          this.snapshot = response.body as BicamSnapshot;
          this.overview = null;
          this.loadOverview();
          return;
        }
        this.detail = response.body as BicamProjectDetail;
        this.snapshot = this.detail.snapshot;
        if (this.overview?.snapshot.batchId !== this.detail.snapshot.batchId) this.loadOverview();
      },
      error: (error: HttpErrorResponse) => {
        this.detailLoading = false;
        this.detailError = error.status === 404
          ? 'This row is not in the current snapshot. Project row IDs can change when data is refreshed.'
          : error.status === 503
            ? 'The data source is currently unavailable. Please try again later.'
            : 'We could not load this project. Please try again.';
      }
    });
  }
}
