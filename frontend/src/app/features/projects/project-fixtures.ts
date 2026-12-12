import { ProjectPage } from './project.models';

const weekdaySchedule = {
  monday: [{ start: '09:00', end: '17:00' }],
  tuesday: [{ start: '09:00', end: '17:00' }],
  wednesday: [{ start: '09:00', end: '17:00' }],
  thursday: [{ start: '09:00', end: '17:00' }],
  friday: [{ start: '09:00', end: '17:00' }],
  saturday: [],
  sunday: [],
};

export const DEMO_PROJECTS: ProjectPage = {
  items: [
    {
      id: '18a0984e-7a8a-4f82-9c4c-f0f69d38c280',
      name: 'Community garden',
      description: 'Plan seasonal work and volunteer capacity.',
      status: 'active',
      workingCalendar: {
        timeZone: 'America/Los_Angeles',
        weeklySchedule: weekdaySchedule,
        excludedDates: [],
      },
      capacityHoursPerWorkingDay: 6,
      createdAt: '2026-04-04T16:30:00Z',
      updatedAt: '2026-04-18T09:15:00Z',
    },
    {
      id: '6792d36e-b064-4494-95ea-f7df2d58f42c',
      name: 'Home studio',
      description: 'A focused list for improving the workspace.',
      status: 'active',
      workingCalendar: {
        timeZone: 'America/Los_Angeles',
        weeklySchedule: weekdaySchedule,
        excludedDates: [],
      },
      capacityHoursPerWorkingDay: 4,
      createdAt: '2026-03-26T14:00:00Z',
      updatedAt: '2026-04-15T17:20:00Z',
    },
    {
      id: 'f04b2b99-23ed-4ba8-b5d7-9e83e77e6c19',
      name: 'Open source release',
      description: 'Prepare documentation and ship the next milestone.',
      status: 'active',
      workingCalendar: {
        timeZone: 'Europe/London',
        weeklySchedule: weekdaySchedule,
        excludedDates: [],
      },
      capacityHoursPerWorkingDay: 5,
      createdAt: '2026-03-12T10:00:00Z',
      updatedAt: '2026-04-10T12:45:00Z',
    },
  ],
};
