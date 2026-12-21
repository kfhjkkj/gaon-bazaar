import { Component, inject, ChangeDetectionStrategy } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { CartService } from '../../core/cart.service';
import { TranslatePipe } from '../../core/i18n/translate.pipe';

/** Bottom navigation: Home, Orders, Cart (with item count). Used on the main screens. */
@Component({
  selector: 'app-bottom-nav',
  imports: [RouterLink, RouterLinkActive, TranslatePipe],
  templateUrl: './bottom-nav.component.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrl: './bottom-nav.component.scss',
})
export class BottomNavComponent {
  cart = inject(CartService);
}
