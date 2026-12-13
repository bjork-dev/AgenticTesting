import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, delay, of } from 'rxjs';
import { DEMO_PROJECTS } from './project-fixtures';
import { DataMode, ProjectPage } from './project.models';

const API_BASE_URL = 'http://127.0.0.1:5000/api/v1';

@Injectable({ providedIn: 'root' })
export class ProjectsApi {
  private readonly http = inject(HttpClient);

  list(mode: DataMode, cursor?: string): Observable<ProjectPage> {
    if (mode === 'mock') {
      return of(DEMO_PROJECTS).pipe(delay(250));
    }

    let params = new HttpParams().set('limit', '50');
    if (cursor) {
      params = params.set('cursor', cursor);
    }

    return this.http.get<ProjectPage>(`${API_BASE_URL}/projects`, { params });
  }
}
