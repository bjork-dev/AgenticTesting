import { HttpErrorResponse } from '@angular/common/http';
import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { Subject, catchError, map, of, switchMap, tap } from 'rxjs';
import { ZardButtonComponent } from '@/shared/components/button';
import { DataMode, Project } from './project.models';
import { ProjectsApi } from './projects-api';

type LoadRequest = { mode: DataMode; cursor?: string };
type LoadResult =
  | { kind: 'success'; projects: Project[]; cursor: string | undefined; append: boolean }
  | { kind: 'failure'; message: string };

@Component({
  selector: 'app-projects-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [DatePipe, RouterLink, ZardButtonComponent],
  templateUrl: './projects-page.html',
  styleUrl: './projects-page.css',
})
export class ProjectsPage {
  private readonly api = inject(ProjectsApi);
  private readonly destroyRef = inject(DestroyRef);
  private readonly requests = new Subject<LoadRequest>();

  readonly mode = signal<DataMode>('mock');
  readonly projects = signal<Project[]>([]);
  readonly nextCursor = signal<string | undefined>(undefined);
  readonly isLoading = signal(false);
  readonly errorMessage = signal<string | undefined>(undefined);

  constructor() {
    this.requests
      .pipe(
        tap(({ cursor }) => {
          this.isLoading.set(true);
          this.errorMessage.set(undefined);
          if (!cursor) {
            this.projects.set([]);
            this.nextCursor.set(undefined);
          }
        }),
        switchMap(({ mode, cursor }) =>
          this.load(mode, cursor).pipe(
            map((page): LoadResult => ({
              kind: 'success',
              projects: page.items,
              cursor: page.nextCursor,
              append: Boolean(cursor),
            })),
            catchError((error: unknown) =>
              of<LoadResult>({ kind: 'failure', message: this.getErrorMessage(mode, error) }),
            ),
          ),
        ),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((result) => {
        this.isLoading.set(false);
        if (result.kind === 'failure') {
          this.errorMessage.set(result.message);
          return;
        }

        this.projects.update((projects) =>
          result.append ? [...projects, ...result.projects] : result.projects,
        );
        this.nextCursor.set(result.cursor);
      });

    this.requests.next({ mode: this.mode() });
  }

  setMode(mode: DataMode): void {
    if (mode === this.mode()) {
      return;
    }
    this.mode.set(mode);
    this.requests.next({ mode });
  }

  refresh(): void {
    this.requests.next({ mode: this.mode() });
  }

  loadMore(): void {
    const cursor = this.nextCursor();
    if (cursor && !this.isLoading()) {
      this.requests.next({ mode: this.mode(), cursor });
    }
  }

  private load(mode: DataMode, cursor?: string) {
    return this.api.list(mode, cursor);
  }

  private getErrorMessage(mode: DataMode, error: unknown): string {
    if (mode === 'live' && error instanceof HttpErrorResponse && error.status === 0) {
      return 'The local API could not be reached. Check that the backend is running and ready.';
    }
    return 'Projects could not be loaded. Try again.';
  }
}
