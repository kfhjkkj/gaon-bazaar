import { Component, input, output, ChangeDetectionStrategy } from '@angular/core';
import { TranslatePipe } from '../../core/i18n/translate.pipe';

/** "− 2 +" control. It only reports clicks, the parent changes the cart. */
@Component({
  selector: 'app-quantity-stepper',
  imports: [TranslatePipe],
  templateUrl: './quantity-stepper.component.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrl: './quantity-stepper.component.scss',
})
export class QuantityStepperComponent {
  quantity = input.required<number>();
  decrease = output<void>();
  increase = output<void>();
}
