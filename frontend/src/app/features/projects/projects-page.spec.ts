import { HttpErrorResponse } from '@angular/common/http';
import { provideRouter } from '@angular/router';
import { TestBed } from '@angular/core/testing';
import { Observable, Subject, finalize, of, throwError } from 'rxjs';
import type { Mock } from 'vitest';
import { DataMode, Project, ProjectPage } from './project.models';
import { ProjectsApi } from './projects-api';
import { ProjectsPage } from './projects-page';

type ListProjects = (mode: DataMode, cursor?: string) => Observable<ProjectPage>;

const weeklySchedule = {
  monday: [{ start: '09:00', end: '17:00' }],
  tuesday: [{ start: '09:00', end: '17:00' }],
  wednesday: [{ start: '09:00', end: '17:00' }],
  thursday: [{ start: '09:00', end: '17:00' }],
  friday: [{ start: '09:00', end: '17:00' }],
  saturday: [],
  sunday: [],
};

describe('ProjectsPage', () => {
  let listProjects: Mock<ListProjects>;

  const garden: Project = {
    id: '18a0984e-7a8a-4f82-9c4c-f0f69d38c280',
    name: 'Community garden',
    description: 'Plan seasonal work and volunteer capacity.',
    status: 'active',
    workingCalendar: {
      timeZone: 'America/Los_Angeles',
      weeklySchedule,
      excludedDates: [],
    },
    capacityHoursPerWorkingDay: 6,
    createdAt: '2026-12-12T09:00:00Z',
    updatedAt: '2026-12-12T10:00:00Z',
  };

  const studio: Project = {
    ...garden,
    id: '6792d36e-b064-4494-95ea-f7df2d58f42c',
    name: 'Home studio',
    description: 'Improve the workspace.',
    status: 'archived',
    capacityHoursPerWorkingDay: 4,
  };

  beforeEach(async () => {
    listProjects = vi.fn<ListProjects>().mockReturnValue(of({ items: [] }));
    await TestBed.configureTestingModule({
      imports: [ProjectsPage],
      providers: [
        provideRouter([]),
        { provide: ProjectsApi, useValue: { list: listProjects } },
      ],
    }).compileComponents();
  });

  function render() {
    const fixture = TestBed.createComponent(ProjectsPage);
    fixture.detectChanges();
    return fixture;
  }

  it('ProjectsPage_RequestStarts_ExposesLoadingSignalAndBusyView', () => {
    const pending = new Subject<ProjectPage>();
    listProjects.mockReturnValue(pending.asObservable());

    const fixture = render();

    expect(fixture.componentInstance.isLoading()).toBe(true);
    expect(fixture.nativeElement.querySelector('[role="status"]')?.textContent).toContain(
      'Loading projects',
    );
    expect(
      fixture.nativeElement
        .querySelector('[role="region"][aria-labelledby="project-list-title"]')
        ?.getAttribute('aria-busy'),
    ).toBe('true');
  });

  it('ProjectsPage_ProjectsLoad_RendersRowsAndConcreteSignalState', () => {
    listProjects.mockReturnValue(of({ items: [garden, studio] }));

    const fixture = render();
    const rows = fixture.nativeElement.querySelectorAll('tbody tr');

    expect(fixture.componentInstance.isLoading()).toBe(false);
    expect(fixture.componentInstance.projects().map((project) => project.name)).toEqual([
      'Community garden',
      'Home studio',
    ]);
    expect(fixture.componentInstance.projects()[0].capacityHoursPerWorkingDay).toBe(6);
    expect(rows.length).toBe(2);
    expect(rows[0].textContent).toContain('Community garden');
    expect(rows[0].textContent).toContain('America/Los_Angeles');
    expect(rows[1].textContent).toContain('archived');
  });

  it('ProjectsPage_EmptyPage_RendersEmptyState', () => {
    listProjects.mockReturnValue(of({ items: [] }));

    const fixture = render();

    expect(fixture.componentInstance.projects()).toEqual([]);
    expect(fixture.nativeElement.querySelector('.empty-state h3')?.textContent).toContain(
      'No projects yet',
    );
    expect(fixture.nativeElement.querySelector('[role="status"]')?.textContent).toContain(
      '0 projects',
    );
  });

  it('ProjectsPage_LiveApiUnreachable_ShowsSafeErrorInsteadOfEmptySuccess', () => {
    listProjects
      .mockReturnValueOnce(new Subject<ProjectPage>().asObservable())
      .mockReturnValueOnce(throwError(() => new HttpErrorResponse({ status: 0 })));

    const fixture = render();
    fixture.componentInstance.setMode('live');
    fixture.detectChanges();

    expect(fixture.componentInstance.mode()).toBe('live');
    expect(fixture.componentInstance.errorMessage()).toBe(
      'The local API could not be reached. Check that the backend is running and ready.',
    );
    expect(fixture.nativeElement.querySelector('[role="alert"]')?.textContent).toContain(
      'Unable to show projects',
    );
    expect(fixture.nativeElement.querySelector('.empty-state')).toBeNull();
    expect(fixture.nativeElement.querySelectorAll('tbody tr').length).toBe(0);
  });

  it('ProjectsPage_ServerFailure_ShowsGenericErrorState', () => {
    listProjects
      .mockReturnValueOnce(new Subject<ProjectPage>().asObservable())
      .mockReturnValueOnce(throwError(() => new HttpErrorResponse({ status: 503 })));

    const fixture = render();
    fixture.componentInstance.setMode('live');
    fixture.detectChanges();

    expect(fixture.componentInstance.errorMessage()).toBe(
      'Projects could not be loaded. Try again.',
    );
    expect(fixture.nativeElement.querySelector('[role="alert"]')?.textContent).toContain(
      'Projects could not be loaded. Try again.',
    );
    expect(fixture.nativeElement.querySelector('.empty-state')).toBeNull();
  });

  it('ProjectsPage_Refresh_ReloadsCurrentModeAndClearsPriorError', () => {
    listProjects
      .mockReturnValueOnce(of({ items: [garden] }))
      .mockReturnValueOnce(throwError(() => new HttpErrorResponse({ status: 503 })))
      .mockReturnValueOnce(of({ items: [studio] }));

    const fixture = render();
    fixture.componentInstance.setMode('live');
    expect(fixture.componentInstance.errorMessage()).toBe(
      'Projects could not be loaded. Try again.',
    );

    fixture.componentInstance.refresh();
    fixture.detectChanges();

    expect(listProjects).toHaveBeenNthCalledWith(3, 'live', undefined);
    expect(fixture.componentInstance.errorMessage()).toBeUndefined();
    expect(fixture.componentInstance.projects().map((project) => project.name)).toEqual([
      'Home studio',
    ]);
    expect(fixture.nativeElement.querySelector('[role="alert"]')).toBeNull();
  });

  it('ProjectsPage_SupersededRequest_CancelsOldAndUsesLatestResponse', () => {
    const staleResponse = new Subject<ProjectPage>();
    const latestResponse = new Subject<ProjectPage>();
    let oldRequestCancelled = false;
    listProjects
      .mockReturnValueOnce(
        staleResponse.pipe(finalize(() => (oldRequestCancelled = true))),
      )
      .mockReturnValueOnce(latestResponse.asObservable());

    const fixture = render();
    const buttons = fixture.nativeElement.querySelectorAll('button') as NodeListOf<HTMLButtonElement>;
    const liveModeButton = Array.from(buttons).find(
      (button) => button.textContent?.trim() === 'Local API',
    );

    expect(liveModeButton).toBeDefined();
    liveModeButton?.click();
    fixture.detectChanges();

    expect(fixture.componentInstance.mode()).toBe('live');
    expect(oldRequestCancelled).toBe(true);
    staleResponse.next({ items: [garden] });
    latestResponse.next({ items: [studio] });
    fixture.detectChanges();

    expect(fixture.componentInstance.projects().map((project) => project.name)).toEqual([
      'Home studio',
    ]);
    expect(fixture.nativeElement.querySelectorAll('tbody tr').length).toBe(1);
    expect(fixture.nativeElement.querySelector('tbody tr')?.textContent).toContain('Home studio');
    expect(fixture.nativeElement.querySelector('tbody tr')?.textContent).not.toContain(
      'Community garden',
    );
  });

  it('ProjectsPage_LoadMore_AppendsPageUsingNextCursor', () => {
    const secondPage = new Subject<ProjectPage>();
    listProjects
      .mockReturnValueOnce(of({ items: [garden], nextCursor: 'cursor-page-two' }))
      .mockReturnValueOnce(secondPage.asObservable());

    const fixture = render();

    expect(fixture.componentInstance.projects().map((project) => project.name)).toEqual([
      'Community garden',
    ]);
    fixture.componentInstance.loadMore();

    expect(listProjects).toHaveBeenNthCalledWith(2, 'mock', 'cursor-page-two');
    expect(fixture.componentInstance.isLoading()).toBe(true);
    secondPage.next({ items: [studio] });
    fixture.detectChanges();

    expect(fixture.componentInstance.projects().map((project) => project.name)).toEqual([
      'Community garden',
      'Home studio',
    ]);
    expect(fixture.componentInstance.nextCursor()).toBeUndefined();
    expect(fixture.nativeElement.querySelectorAll('tbody tr').length).toBe(2);
  });
});
