import { IDLE_MINUTES, WARNING_SECONDS, sessionState } from './session-timeout.service';

describe('sessionState', () => {
  const minute = 60 * 1000;
  const warningStart = IDLE_MINUTES * minute - WARNING_SECONDS * 1000;

  it('keeps the session while the user is active', () => {
    expect(sessionState(0)).toBe('active');
    expect(sessionState(warningStart - 1)).toBe('active');
  });

  it('warns in the last minute', () => {
    expect(sessionState(warningStart)).toBe('warning');
    expect(sessionState(IDLE_MINUTES * minute - 1)).toBe('warning');
  });

  it('signs out after 15 minutes without activity', () => {
    expect(sessionState(IDLE_MINUTES * minute)).toBe('expired');
  });
});
