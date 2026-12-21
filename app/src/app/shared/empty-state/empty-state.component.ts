import { Component, input, ChangeDetectionStrategy } from '@angular/core';

/** Big emoji with a message, shown when a list is empty (empty cart, no orders, no shops). */
@Component({
  selector: 'app-empty-state',
  standalone: true,
  templateUrl: './empty-state.component.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrl: './empty-state.component.scss',
})
export class EmptyStateComponent {
  emoji = input.required<string>();
  title = input.required<string>();
  hint = input('');
}
