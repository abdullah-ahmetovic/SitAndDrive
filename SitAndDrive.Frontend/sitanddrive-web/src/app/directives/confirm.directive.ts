import { Directive, EventEmitter, HostListener, Input, Output } from '@angular/core';
import { NotificationService } from '../services/notification.service';

/**
 * Asks for confirmation before an action, in the shared dialog:
 * <button appConfirm="Obrisati ovu sliku?" confirmTitle="Brisanje" confirmText="Obriši" (confirmed)="delete()">
 * The (confirmed) event fires only when the user clicks the confirm button, so the component
 * method does only the action itself.
 */
@Directive({ selector: '[appConfirm]', standalone: false })
export class ConfirmDirective {
  /** The question in the dialog. */
  @Input('appConfirm') message = 'Da li ste sigurni?';
  @Input() confirmTitle = 'Potvrda';
  @Input() confirmText = 'Potvrdi';
  /** Red confirm button, for actions that remove something. */
  @Input() confirmDanger = false;

  @Output() confirmed = new EventEmitter<void>();

  constructor(private notify: NotificationService) {}

  @HostListener('click')
  onClick(): void {
    this.notify
      .confirm(this.confirmTitle, this.message, this.confirmText, this.confirmDanger)
      .subscribe((ok) => {
        if (ok) {
          this.confirmed.emit();
        }
      });
  }
}
