import { ViewportScroller } from '@angular/common';
import { afterNextRender, Component, Injector, OnDestroy, OnInit } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { Subscription } from 'rxjs';
import { formatAmount } from './bicam-api';
import { BicamPageService } from './bicam-page.service';

@Component({
  selector: 'app-root',
  templateUrl: './app.html',
  standalone: false,
  styleUrl: './app.css',
  providers: [BicamPageService]
})
export class App implements OnInit, OnDestroy {
  readonly formatAmount = formatAmount;
  private routeSubscription?: Subscription;
  private detailSubscription?: Subscription;

  constructor(
    public state: BicamPageService,
    private route: ActivatedRoute,
    private router: Router,
    private viewport: ViewportScroller,
    private injector: Injector
  ) {}

  ngOnInit(): void {
    this.detailSubscription = this.state.detailSettled.subscribe(() => this.scrollToDetailAfterRender());
    this.routeSubscription = this.route.queryParamMap.subscribe(params => {
      const query = (params.get('q') ?? '').slice(0, 200);
      const projectId = params.get('project');
      this.state.setRoute(
        query,
        projectId,
        projectId ? params.get('batchId') : null,
        !!projectId && params.get('from') === 'unverified'
      );
    });
    this.state.loadOverview();
  }

  ngOnDestroy(): void {
    this.routeSubscription?.unsubscribe();
    this.detailSubscription?.unsubscribe();
  }

  search(value: string): void {
    const q = value.trim().slice(0, 200);
    if (q === this.state.query && !this.state.projectId) {
      this.state.loadProjects();
      return;
    }
    void this.router.navigate([], { queryParams: { q: q || null } });
  }

  showProjectList(event: MouseEvent): void {
    if (event.button !== 0 || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;
    event.preventDefault();
    void this.router.navigate(['/'], { queryParams: { q: this.state.query || null }, fragment: 'projects' }).then(navigated => {
      if (navigated || !this.state.projectId) this.viewport.scrollToAnchor('projects');
    });
  }

  private scrollToDetailAfterRender(): void {
    if (this.route.snapshot.fragment !== 'project-details') return;
    const projectId = this.state.projectId;
    afterNextRender(() => {
      if (this.state.projectId === projectId && this.route.snapshot.fragment === 'project-details') {
        this.viewport.scrollToAnchor('project-details');
      }
    }, { injector: this.injector });
  }
}
