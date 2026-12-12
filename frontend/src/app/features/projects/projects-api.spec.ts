import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ProjectPage } from './project.models';
import { ProjectsApi } from './projects-api';

const weeklySchedule = {
  monday: [{ start: '09:00', end: '17:00' }],
  tuesday: [{ start: '09:00', end: '17:00' }],
  wednesday: [{ start: '09:00', end: '17:00' }],
  thursday: [{ start: '09:00', end: '17:00' }],
  friday: [{ start: '09:00', end: '17:00' }],
  saturday: [],
  sunday: [],
};

describe('ProjectsApi', () => {
  let api: ProjectsApi;
  let http: HttpTestingController;

  const projectPage: ProjectPage = {
    items: [
      {
        id: '18a0984e-7a8a-4f82-9c4c-f0f69d38c280',
        name: 'Community garden',
        description: 'Plan seasonal work and volunteer capacity.',
        status: 'active',
        workingCalendar: {
          timeZone: 'America/Los_Angeles',
          weeklySchedule,
          excludedDates: ['2026-12-25'],
        },
        capacityHoursPerWorkingDay: 6,
        createdAt: '2026-12-12T09:00:00Z',
        updatedAt: '2026-12-12T10:00:00Z',
      },
    ],
    nextCursor: 'cursor-next',
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    api = TestBed.inject(ProjectsApi);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
    vi.useRealTimers();
  });

  it('ProjectsApi_LiveMode_SendsDefaultLimitAndMapsTypedPage', () => {
    let received: ProjectPage | undefined;

    api.list('live').subscribe((page) => (received = page));

    const request = http.expectOne('http://127.0.0.1:5000/api/v1/projects?limit=50');
    expect(request.request.method).toBe('GET');
    request.flush(projectPage);

    expect(received).toEqual(projectPage);
    expect(received?.items[0].name).toBe('Community garden');
    expect(received?.items[0].workingCalendar.timeZone).toBe('America/Los_Angeles');
    expect(received?.nextCursor).toBe('cursor-next');
  });

  it('ProjectsApi_LiveMode_WithCursor_SendsCursorParameter', () => {
    let received: ProjectPage | undefined;

    api.list('live', 'cursor-page-two').subscribe((page) => (received = page));

    const request = http.expectOne(
      (candidate) =>
        candidate.url === 'http://127.0.0.1:5000/api/v1/projects' &&
        candidate.params.get('limit') === '50' &&
        candidate.params.get('cursor') === 'cursor-page-two',
    );
    expect(request.request.method).toBe('GET');
    request.flush({ items: [projectPage.items[0]] });

    expect(received?.items.map((project) => project.id)).toEqual([
      '18a0984e-7a8a-4f82-9c4c-f0f69d38c280',
    ]);
    expect(received?.nextCursor).toBeUndefined();
  });

  it('ProjectsApi_MockMode_ReturnsDemoPage', async () => {
    let received: ProjectPage | undefined;
    vi.useFakeTimers();

    api.list('mock').subscribe((page) => (received = page));
    await vi.advanceTimersByTimeAsync(250);

    expect(received?.items.map((project) => project.name)).toEqual([
      'Community garden',
      'Home studio',
      'Open source release',
    ]);
    expect(received?.items[0].capacityHoursPerWorkingDay).toBe(6);
    expect(received?.nextCursor).toBeUndefined();
  });
});
