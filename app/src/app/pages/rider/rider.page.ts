import { Component, OnDestroy, OnInit, inject, signal, ChangeDetectionStrategy } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { IonButton, IonButtons, IonContent, IonHeader, IonTitle, IonToolbar } from '@ionic/angular/standalone';
import { ApiService } from '../../core/api.service';
import { AuthService } from '../../core/auth.service';
import { I18nService } from '../../core/i18n/i18n.service';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { TranslationKey } from '../../core/i18n/en';
import { openDirections } from '../../core/maps';
import { RiderDelivery } from '../../core/models';
import { RealtimeService } from '../../core/realtime.service';
import { PushNotificationService } from '../../core/push-notification.service';
import { RiderEarnings, RiderFeedbackSummary } from '../../core/models';
import { EmptyStateComponent } from '../../shared/empty-state/empty-state.component';
import { LangSwitchComponent } from '../../shared/lang-switch/lang-switch.component';
import { LoadStateComponent } from '../../shared/load-state/load-state.component';

/**
 * Rider screen. "New deliveries" are orders the shop has marked Ready. The first rider who taps
 * "Take this delivery" gets it. After that the rider walks through: go to shop, picked up, delivered.
 */
@Component({
  selector: 'app-rider',
  imports: [
    IonContent,
    IonHeader,
    IonToolbar,
    IonTitle,
    IonButtons,
    IonButton,
    FormsModule,
    TranslatePipe,
    LangSwitchComponent,
    LoadStateComponent,
    EmptyStateComponent,
  ],
  templateUrl: './rider.page.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrl: './rider.page.scss',
})
export class RiderPage implements OnInit, OnDestroy {
  private api = inject(ApiService);
  private auth = inject(AuthService);
  private router = inject(Router);
  private live = inject(RealtimeService);
  private i18n = inject(I18nService);
  private push = inject(PushNotificationService);

  available = signal<RiderDelivery[]>([]);
  mine = signal<RiderDelivery[]>([]);
  deliveredToday = signal(0);
  loading = signal(true);
  error = signal('');
  earnings = signal<RiderEarnings | null>(null);
  feedback = signal<RiderFeedbackSummary | null>(null);
  payoutAmount = 0;
  payoutUpiId = '';
  locationError = signal('');
  private locationWatchId: number | null = null;
  private lastLocationSentAt = 0;

  ngOnInit() {
    void this.start();
  }

  ngOnDestroy() {
    if (this.locationWatchId !== null) navigator.geolocation.clearWatch(this.locationWatchId);
    const loc = this.lastLocation();
    if (loc) void this.api.updateRiderLocation(loc.latitude, loc.longitude, false);
    void this.live.disconnect();
  }

  private lastPosition: { latitude: number; longitude: number } | null = null;
  private lastLocation() {
    return this.lastPosition;
  }

  async start() {
    this.loading.set(true);
    this.error.set('');
    void this.push.register().catch((error: unknown) => this.error.set(this.i18n.errorMessage(error)));
    this.startLocationUpdates();
    try {
      await this.refresh();
      await this.refreshWallet();
    } catch (e) {
      this.error.set(this.i18n.errorMessage(e));
      return;
    } finally {
      this.loading.set(false);
    }
    await this.listen();
  }

  async refresh() {
    const board = await this.api.riderDeliveries();
    this.available.set(board.available);
    this.mine.set(board.mine);
    this.deliveredToday.set(board.deliveredToday);
  }

  async refreshWallet() {
    const [earnings, feedback] = await Promise.all([this.api.riderEarnings(), this.api.riderFeedback()]);
    this.earnings.set(earnings);
    this.feedback.set(feedback);
  }

  /** The first rider to tap gets it. If someone else was faster, the error says so and the list refreshes. */
  async take(delivery: RiderDelivery) {
    this.push.stopRinging();
    await this.move(delivery, 'RiderAssigned');
  }

  async decline(delivery: RiderDelivery) {
    this.push.stopRinging();
    this.error.set('');
    try {
      await this.api.declineRiderDelivery(delivery.id);
      await this.refresh();
    } catch (e) {
      this.error.set(this.i18n.errorMessage(e));
      await this.refresh().catch(() => undefined);
    }
  }

  async requestWithdrawal() {
    this.error.set('');
    try {
      await this.api.requestRiderWithdrawal(this.payoutAmount, this.payoutUpiId);
      this.payoutAmount = 0;
      await this.refreshWallet();
    } catch (e) {
      this.error.set(this.i18n.errorMessage(e));
    }
  }

  async move(delivery: RiderDelivery, status: 'RiderAssigned' | 'PickedUp' | 'Delivered') {
    this.error.set('');
    try {
      await this.api.setStatus(delivery.id, status);
    } catch (e) {
      this.error.set(this.i18n.errorMessage(e));
    }
    await this.refresh().catch(() => undefined);
  }

  goToShop(d: RiderDelivery) {
    openDirections(d.shopLatitude, d.shopLongitude, d.shopAddress ?? d.shopName);
  }

  goToCustomer(d: RiderDelivery) {
    openDirections(null, null, d.deliveryAddress);
  }

  roundTripKm(d: RiderDelivery): string {
    return d.deliveryDistanceKm ? (d.deliveryDistanceKm * 2).toFixed(1) : '0';
  }

  payoutStatusKey(status: 'Pending' | 'Paid' | 'Rejected'): TranslationKey {
    return `rider.payout.${status}`;
  }

  logout() {
    this.auth.logout();
    void this.router.navigateByUrl('/login', { replaceUrl: true });
  }

  /** Live updates are a bonus: if they fail, the rider can still reopen the screen to refresh. */
  private async listen() {
    try {
      await this.live.on('DeliveryAvailable', () => {
        this.push.ringLocally();
        void this.refresh();
      });
      await this.live.on('DeliveryTaken', () => void this.refresh());
    } catch {
      /* ignore */
    }
  }

  private startLocationUpdates() {
    if (!navigator.geolocation || this.locationWatchId !== null) {
      if (!navigator.geolocation) this.locationError.set(this.i18n.t('rider.locationUnavailable'));
      return;
    }
    this.locationWatchId = navigator.geolocation.watchPosition(
      (position) => {
        const now = Date.now();
        this.lastPosition = { latitude: position.coords.latitude, longitude: position.coords.longitude };
        if (now - this.lastLocationSentAt < 30_000) return;
        this.lastLocationSentAt = now;
        void this.api.updateRiderLocation(position.coords.latitude, position.coords.longitude)
          .then(() => this.locationError.set(''))
          .catch((error: unknown) => this.error.set(this.i18n.errorMessage(error)));
      },
      () => this.locationError.set(this.i18n.t('rider.locationPermission')),
      { enableHighAccuracy: true, maximumAge: 15_000, timeout: 20_000 },
    );
  }
}
