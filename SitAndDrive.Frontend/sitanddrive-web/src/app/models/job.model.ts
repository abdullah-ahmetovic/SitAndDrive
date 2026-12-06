import { PageResult } from './car.model';

export enum JobRunStatus {
  Running = 0,
  Succeeded = 1,
  Failed = 2,
  Interrupted = 3,
}

export enum JobTrigger {
  Scheduler = 0,
  Manual = 1,
}

export const JOB_RUN_STATUS_LABELS: Record<number, string> = {
  [JobRunStatus.Running]: 'U toku',
  [JobRunStatus.Succeeded]: 'Uspješno',
  [JobRunStatus.Failed]: 'Greška',
  [JobRunStatus.Interrupted]: 'Prekinuto',
};

export const JOB_TRIGGER_LABELS: Record<number, string> = {
  [JobTrigger.Scheduler]: 'Automatski',
  [JobTrigger.Manual]: 'Ručno',
};

export interface JobRun {
  id: number;
  jobName: string;
  trigger: JobTrigger;
  status: JobRunStatus;
  startedAtUtc: string;
  finishedAtUtc: string | null;
  processedCount: number;
  error: string | null;
}

export interface JobsOverview {
  jobName: string;
  nextRunUtc: string;
  runs: PageResult<JobRun>;
}
