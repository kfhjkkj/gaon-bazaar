import { Component, computed, inject, signal, ChangeDetectionStrategy, OnInit } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import {
  IonBackButton,
  IonButton,
  IonButtons,
  IonContent,
  IonHeader,
  IonSpinner,
  IonTitle,
  IonToolbar,
} from '@ionic/angular/standalone';
import { environment } from '../../../environments/environment';
import { ApiService } from '../../core/api.service';
import { AuthService } from '../../core/auth.service';
import { CartService, linePrice } from '../../core/cart.service';
import { CustomerAddressService } from '../../core/customer-address.service';
import { I18nService } from '../../core/i18n/i18n.service';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { OrderType, PaymentMethod, ShopKind } from '../../core/models';
import { EmptyStateComponent } from '../../shared/empty-state/empty-state.component';
import { QuantityStepperComponent } from '../../shared/quantity-stepper/quantity-stepper.component';

/** Cart review: choose pickup or delivery, choose payment, place the order. */
@Component({
  selector: 'app-checkout',
  imports: [
    IonContent,
    IonHeader,
    IonToolbar,
    IonTitle,
    IonButtons,
    IonBackButton,
    IonButton,
    IonSpinner,
    FormsModule,
    TranslatePipe,
    QuantityStepperComponent,
    EmptyStateComponent,
  ],
  templateUrl: './checkout.page.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrl: './checkout.page.scss',
})
export class CheckoutPage implements OnInit {
  private api = inject(ApiService);
  private router = inject(Router);
  private auth = inject(AuthService);
  private addresses = inject(CustomerAddressService);
  i18n = inject(I18nService);
  cart = inject(CartService);

  /** Features that are switched on or off in environment.ts */
  readonly features = environment.features;
  readonly platformFee = environment.platformFee;
  readonly bagFee = 5;

  orderType = signal<OrderType>('Pickup');
  payment = signal<PaymentMethod>('Cash');
  busy = signal(false);
  bagRequested = signal(false);
  cutleryRequested = signal(false);
  shopKind = signal<ShopKind | null>(null);
  loadingShop = signal(false);
  error = signal('');
  cartReviewNotice = signal('');

  // Plain fields because they are bound with [(ngModel)].
  address = this.addresses.getFor(this.auth.user()?.phone);
  note = '';
  deliveryLatitude = signal<number | null>(null);
  deliveryLongitude = signal<number | null>(null);
  locationError = signal('');

  price = linePrice;

  /** Delivery fee for this cart: free when the items add up to freeAbove or more. Pickup is always free. */
  deliveryFee = computed(() => {
    if (this.orderType() !== 'Delivery') return 0;
    return this.cart.total() >= environment.delivery.freeAbove ? 0 : environment.delivery.fee;
  });

  /** How many rupees more the customer must add to get free delivery. */
  amountForFreeDelivery = computed(() => Math.max(0, Math.ceil(environment.delivery.freeAbove - this.cart.total())));

  grandTotal = computed(() => this.cart.total() + this.deliveryFee() + this.platformFee + (this.bagRequested() ? this.bagFee : 0));

  ngOnInit() {
    void this.loadShopKind();
    if ('geolocation' in navigator) {
      navigator.geolocation.getCurrentPosition(
        (position) => {
          this.deliveryLatitude.set(position.coords.latitude);
          this.deliveryLongitude.set(position.coords.longitude);
        },
        () => this.locationError.set('Location permission is needed to calculate rider distance.'),
      );
    }
  }

  async loadShopKind() {
    const shopId = this.cart.shopId();
    if (shopId === null) return;
    this.loadingShop.set(true);
    this.error.set('');
    try {
      const menu = await this.api.menu(shopId);
      this.shopKind.set(menu.shop.kind);
      this.bagRequested.set(false);
      this.cutleryRequested.set(false);
      const refreshed = this.cart.syncFromMenu(menu.items);
      this.cartReviewNotice.set(
        refreshed.priceChanged || refreshed.stockChanged || refreshed.itemsRemoved
          ? this.i18n.t('checkout.cartNeedsReview')
          : '',
      );
    } catch (e) {
      this.error.set(this.i18n.errorMessage(e));
    } finally {
      this.loadingShop.set(false);
    }
  }

  goHome() {
    void this.router.navigateByUrl('/home');
  }

  async placeOrder() {
    const shopId = this.cart.shopId();
    if (shopId === null) return;

    this.busy.set(true);
    this.error.set('');
    try {
      const order = await this.api.createOrder({
        shopId,
        orderType: this.orderType(),
        paymentMethod: this.payment(),
        deliveryAddress: this.orderType() === 'Delivery' ? this.address : null,
        deliveryLatitude: this.orderType() === 'Delivery' ? this.deliveryLatitude() : null,
        deliveryLongitude: this.orderType() === 'Delivery' ? this.deliveryLongitude() : null,
        note: this.note || null,
        bagRequested: this.shopKind() === 'Grocery' && this.bagRequested(),
        cutleryRequested: this.shopKind() === 'Restaurant' && this.cutleryRequested(),
        items: this.cart.lines().map((line) => ({
          menuItemId: line.item.id,
          quantity: line.qty,
          size: line.size,
          expectedUnitPrice: this.price(line),
        })),
      });
      this.cart.clear();
      await this.router.navigate(['/order', order.id], { replaceUrl: true });
    } catch (e) {
      if (e instanceof HttpErrorResponse
        && ['PRICE_CHANGED', 'ITEM_SOLD_OUT', 'ITEM_LOW_STOCK', 'ITEMS_NOT_IN_SHOP'].includes(e.error?.code)) {
        const refreshed = await this.refreshCartAfterConflict(shopId);
        if (!refreshed) return;
      }
      this.error.set(this.i18n.errorMessage(e));
    } finally {
      this.busy.set(false);
    }
  }

  private async refreshCartAfterConflict(shopId: number) {
    try {
      const menu = await this.api.menu(shopId);
      this.shopKind.set(menu.shop.kind);
      this.cart.syncFromMenu(menu.items);
      this.cartReviewNotice.set(this.i18n.t('checkout.cartNeedsReview'));
      return true;
    } catch (e) {
      this.error.set(this.i18n.errorMessage(e));
      return false;
    }
  }
}
