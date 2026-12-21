import { Component, inject, input, output, ChangeDetectionStrategy } from '@angular/core';
import { CartService } from '../../core/cart.service';
import { I18nService } from '../../core/i18n/i18n.service';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { MenuItem } from '../../core/models';
import { packPrice, packSizesOf } from '../../core/pack-sizes';
import { QuantityStepperComponent } from '../quantity-stepper/quantity-stepper.component';

/** Bottom sheet for items sold by weight: pick 250 g, 500 g, 1 kg, 2 kg or 5 kg, each with its own price and quantity. */
@Component({
  selector: 'app-pack-size-sheet',
  imports: [TranslatePipe, QuantityStepperComponent],
  templateUrl: './pack-size-sheet.component.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrl: './pack-size-sheet.component.scss',
})
export class PackSizeSheetComponent {
  cart = inject(CartService);
  i18n = inject(I18nService);

  item = input<MenuItem | null>(null);
  shopOpen = input(true);
  dismiss = output<void>();
  add = output<number>();

  sizesOf = packSizesOf;
  price = packPrice;
}
