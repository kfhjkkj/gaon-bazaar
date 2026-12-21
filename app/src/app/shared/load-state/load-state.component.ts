import { Component, input, output, ChangeDetectionStrategy } from '@angular/core';
import { IonButton } from '@ionic/angular/standalone';
import { TranslatePipe } from '../../core/i18n/translate.pipe';

/** Shows a spinner while loading, or an error message with a "Try again" button. */
@Component({
  selector: 'app-load-state',
  imports: [IonButton, TranslatePipe],
  templateUrl: './load-state.component.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrl: './load-state.component.scss',
})
export class LoadStateComponent {
  loading = input(false);
  error = input('');
  retry = output<void>();
}
