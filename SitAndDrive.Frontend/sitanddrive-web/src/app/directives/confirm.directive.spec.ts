import { of } from 'rxjs';
import { NotificationService } from '../services/notification.service';
import { ConfirmDirective } from './confirm.directive';

describe('ConfirmDirective', () => {
  function directiveWithAnswer(answer: boolean) {
    const confirm = vi.fn(() => of(answer));
    const directive = new ConfirmDirective({ confirm } as unknown as NotificationService);
    const emitted = vi.fn();
    directive.confirmed.subscribe(emitted);
    return { directive, confirm, emitted };
  }

  it('fires confirmed when the user confirms', () => {
    const { directive, confirm, emitted } = directiveWithAnswer(true);
    directive.message = 'Obrisati sliku?';
    directive.confirmTitle = 'Brisanje slike';
    directive.confirmText = 'Obriši';
    directive.confirmDanger = true;

    directive.onClick();

    expect(confirm).toHaveBeenCalledWith('Brisanje slike', 'Obrisati sliku?', 'Obriši', true);
    expect(emitted).toHaveBeenCalledTimes(1);
  });

  it('does nothing when the user cancels', () => {
    const { directive, emitted } = directiveWithAnswer(false);

    directive.onClick();

    expect(emitted).not.toHaveBeenCalled();
  });
});
