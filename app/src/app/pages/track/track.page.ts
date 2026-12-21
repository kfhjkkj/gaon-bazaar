import { Component, OnDestroy, OnInit, computed, inject, signal, ChangeDetectionStrategy } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { IonBackButton, IonButton, IonButtons, IonContent, IonHeader, IonTitle, IonToolbar } from '@ionic/angular/standalone';
import { ApiService } from '../../core/api.service';
import { Coordinates, distanceBetweenCoordinatesKm } from '../../core/geo';
import { I18nService } from '../../core/i18n/i18n.service';
import { TranslationKey } from '../../core/i18n/en';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { openDirections } from '../../core/maps';
import { OrderDetail, OrderStatus } from '../../core/models';
import { STATUS_EMOJI } from '../../core/status-emoji';
import { RealtimeService } from '../../core/realtime.service';
import { LoadStateComponent } from '../../shared/load-state/load-state.component';
import { LiveRiderMapComponent } from '../../shared/live-rider-map/live-rider-map.component';

/** The steps an order goes through, in order, for each order type. */
const PICKUP_STEPS: OrderStatus[] = ['Placed', 'Accepted', 'Preparing', 'Ready', 'Collected'];
const DELIVERY_STEPS: OrderStatus[] = ['Placed', 'Accepted', 'Preparing', 'Ready', 'RiderAssigned', 'PickedUp', 'Delivered'];

/** Order tracking: current status, steps done so far, and the order summary. Updates live. */
@Component({
  selector: 'app-track',
  imports: [
    IonContent,
    IonHeader,
    IonToolbar,
    IonTitle,
    IonButtons,
    IonBackButton,
    IonButton,
    FormsModule,
    TranslatePipe,
    LoadStateComponent,
    LiveRiderMapComponent,
  ],
  templateUrl: './track.page.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrl: './track.page.scss',
})
export class TrackPage implements OnInit, OnDestroy {
  private route = inject(ActivatedRoute);
  private api = inject(ApiService);
  private live = inject(RealtimeService);
  private i18n = inject(I18nService);

  order = signal<OrderDetail | null>(null);
  loading = signal(true);
  error = signal('');
  feedbackRating = signal(5);
  feedbackComment = '';
  feedbackBusy = signal(false);
  riderLocation = signal<Coordinates | null>(null);
  private orderId = 0;

  // Values the template needs, calculated from the order. They update by themselves.
  steps = computed(() => (this.order()?.orderType === 'Delivery' ? DELIVERY_STEPS : PICKUP_STEPS));
  emoji = computed(() => STATUS_EMOJI[this.order()?.status ?? 'Placed']);
  currentIndex = computed(() => this.steps().indexOf(this.order()?.status ?? 'Placed'));
  isFailed = computed(() => ['Rejected', 'Cancelled'].includes(this.order()?.status ?? ''));
  statusText = computed(() => this.i18n.status(this.order()?.status ?? 'Placed'));
  paymentText = computed(() => {
    const order = this.order();
    return order ? this.i18n.payment(order.paymentMethod) : '';
  });
  remainingDistanceKm = computed(() => {
    const order = this.order();
    const rider = this.riderLocation();
    if (!order || !rider || order.deliveryLatitude === null || order.deliveryLongitude === null) return null;
    return distanceBetweenCoordinatesKm(rider, {
      latitude: order.deliveryLatitude,
      longitude: order.deliveryLongitude,
    });
  });
  remainingDistanceText = computed(() => {
    const distance = this.remainingDistanceKm();
    return distance === null ? null : distance.toFixed(1);
  });
  riderArrivalMessage = computed<TranslationKey>(() => {
    const distance = this.remainingDistanceKm();
    if (this.order()?.status === 'Delivered' || (distance !== null && distance <= 0.2)) return 'track.riderArrived';
    if (distance !== null && distance <= 1) return 'track.riderNear';
    return distance === null ? 'track.waitingForRider' : 'track.riderOnTheWay';
  });

  statusLabel(status: OrderStatus) {
    return this.i18n.status(status);
  }

  async ngOnInit() {
    this.orderId = Number(this.route.snapshot.paramMap.get('id'));
    await this.loadOrder();

    // Live updates are a bonus: if they fail, the screen still shows the latest loaded status.
    try {
      await this.live.joinOrder(this.orderId);
      await this.live.on('OrderStatusChanged', (update: { orderId: number }) => {
        if (update.orderId === this.orderId) void this.loadOrder(false);
      });
      await this.live.on(
        'RiderLocationUpdated',
        (update: { orderId: number; latitude: number | null; longitude: number | null }) => {
          if (update.orderId === this.orderId) {
            this.riderLocation.set(
              update.latitude === null || update.longitude === null
                ? null
                : { latitude: update.latitude, longitude: update.longitude },
            );
          }
        },
      );
    } catch {
      /* ignore */
    }
  }

  ngOnDestroy() {
    void this.live.disconnect();
  }

  async loadOrder(showSpinner = true) {
    if (showSpinner) this.loading.set(true);
    this.error.set('');
    try {
      const order = await this.api.order(this.orderId);
      this.order.set(order);
      this.riderLocation.set(
        order.riderLocation ? { latitude: order.riderLocation.latitude, longitude: order.riderLocation.longitude } : null,
      );
    } catch (e) {
      this.error.set(this.i18n.errorMessage(e));
    } finally {
      this.loading.set(false);
    }
  }

  showDirections(order: OrderDetail) {
    if (order.shop) openDirections(order.shop.latitude, order.shop.longitude, order.shop.addressText);
  }

  async confirmDemoPayment() {
    this.error.set('');
    try {
      await this.api.confirmDemoUpi(this.orderId);
      await this.loadOrder(false);
    } catch (e) {
      this.error.set(this.i18n.errorMessage(e));
    }
  }

  async submitRiderFeedback() {
    this.feedbackBusy.set(true);
    this.error.set('');
    try {
      await this.api.submitRiderFeedback(this.orderId, this.feedbackRating(), this.feedbackComment);
      await this.loadOrder(false);
    } catch (e) {
      this.error.set(this.i18n.errorMessage(e));
    } finally {
      this.feedbackBusy.set(false);
    }
  }
}
