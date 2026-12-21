import { Component, computed, inject, input, ChangeDetectionStrategy } from '@angular/core';
import { RouterLink } from '@angular/router';
import { CartService } from '../../core/cart.service';
import { TranslatePipe } from '../../core/i18n/translate.pipe';

/** Floating bar at the bottom: "2 items · ₹320   View cart ›". Hidden when the cart is empty. */
@Component({
  selector: 'app-cart-bar',
  imports: [RouterLink, TranslatePipe],
  templateUrl: './cart-bar.component.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrl: './cart-bar.component.scss',
})
export class CartBarComponent {
  cart = inject(CartService);

  /** Set to true on screens that also show the bottom navigation. */
  aboveNav = input(false);

  itemsKey = computed(() => (this.cart.count() === 1 ? 'cart.itemOne' : 'cart.itemMany'));
}
