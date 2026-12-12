export type ProjectStatus = 'active' | 'archived';

export interface WorkingInterval {
  start: string;
  end: string;
}

export type Weekday =
  'monday' | 'tuesday' | 'wednesday' | 'thursday' | 'friday' | 'saturday' | 'sunday';

export interface WorkingCalendar {
  timeZone: string;
  weeklySchedule: Record<Weekday, WorkingInterval[]>;
  excludedDates: string[];
}

export interface Project {
  id: string;
  name: string;
  description: string;
  status: ProjectStatus;
  workingCalendar: WorkingCalendar;
  capacityHoursPerWorkingDay: number;
  createdAt: string;
  updatedAt: string;
}

export interface ProjectPage {
  items: Project[];
  nextCursor?: string;
}

export type DataMode = 'mock' | 'live';
