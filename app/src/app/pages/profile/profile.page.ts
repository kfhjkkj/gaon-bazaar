import { Component, OnInit, inject, ChangeDetectionStrategy, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { IonButton, IonContent } from '@ionic/angular/standalone';
import { AuthService } from '../../core/auth.service';
import { ApiService } from '../../core/api.service';
import { I18nService } from '../../core/i18n/i18n.service';
import { RestaurantApplicationSummary } from '../../core/models';
import { CartService } from '../../core/cart.service';
import { CustomerAddressService } from '../../core/customer-address.service';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { BottomNavComponent } from '../../shared/bottom-nav/bottom-nav.component';
import { LangSwitchComponent } from '../../shared/lang-switch/lang-switch.component';

/** The customer's profile: name, mobile number, language and log out. */
@Component({
  selector: 'app-profile',
  imports: [IonContent, IonButton, FormsModule, TranslatePipe, LangSwitchComponent, BottomNavComponent],
  templateUrl: './profile.page.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrl: './profile.page.scss',
})
export class ProfilePage implements OnInit {
  private router = inject(Router);
  private cart = inject(CartService);
  private addresses = inject(CustomerAddressService);
  auth = inject(AuthService);
  private api = inject(ApiService);
  private i18n = inject(I18nService);
  address = this.addresses.getFor(this.auth.user()?.phone);
  addressSaved = false;
  addressSaveFailed = false;
  applications = signal<RestaurantApplicationSummary[]>([]);
  applicationsLoading = signal(true);
  applicationError = signal('');
  applicationBusy = signal(false);
  imageBusy = signal(false);
  locationBusy = signal(false);
  applicationSubmitted = signal(false);
  restaurantPhotoUrl = signal<string | null>(null);
  restaurantLocation = signal<{ latitude: number; longitude: number } | null>(null);
  restaurantName = '';
  restaurantDescription = '';
  restaurantAddress = '';
  googlePlaceId = '';

  ngOnInit() {
    if (this.auth.user()?.role === 'Customer') void this.loadApplications();
  }

  async loadApplications() {
    this.applicationsLoading.set(true);
    this.applicationError.set('');
    try {
      this.applications.set(await this.api.myRestaurantApplications());
    } catch (error) {
      this.applicationError.set(this.i18n.errorMessage(error));
    } finally {
      this.applicationsLoading.set(false);
    }
  }

  canApplyForRestaurant() {
    return !this.applicationsLoading()
      && !this.applications().some((application) => application.status === 'Pending' || application.status === 'Approved');
  }

  async uploadRestaurantPhoto(event: Event) {
    const file = (event.target as HTMLInputElement).files?.[0];
    if (!file) return;
    this.imageBusy.set(true);
    this.applicationError.set('');
    try {
      const result = await this.api.uploadApplicationImage(file);
      this.restaurantPhotoUrl.set(result.url);
    } catch (error) {
      this.applicationError.set(this.i18n.errorMessage(error));
    } finally {
      this.imageBusy.set(false);
    }
  }

  captureRestaurantLocation() {
    if (!navigator.geolocation) {
      this.applicationError.set(this.i18n.t('profile.locationUnavailable'));
      return;
    }
    this.locationBusy.set(true);
    this.applicationError.set('');
    navigator.geolocation.getCurrentPosition(
      (position) => {
        this.restaurantLocation.set({
          latitude: position.coords.latitude,
          longitude: position.coords.longitude,
        });
        this.locationBusy.set(false);
      },
      () => {
        this.applicationError.set(this.i18n.t('profile.locationFailed'));
        this.locationBusy.set(false);
      },
      { enableHighAccuracy: true, timeout: 20_000, maximumAge: 0 },
    );
  }

  async submitRestaurantApplication() {
    this.applicationBusy.set(true);
    this.applicationError.set('');
    this.applicationSubmitted.set(false);
    try {
      await this.api.applyForRestaurant({
        name: this.restaurantName,
        description: this.restaurantDescription,
        addressText: this.restaurantAddress,
        photoUrl: this.restaurantPhotoUrl(),
        googlePlaceId: this.googlePlaceId,
        latitude: this.restaurantLocation()?.latitude ?? null,
        longitude: this.restaurantLocation()?.longitude ?? null,
      });
      this.applicationSubmitted.set(true);
      this.restaurantName = '';
      this.restaurantDescription = '';
      this.restaurantAddress = '';
      this.googlePlaceId = '';
      this.restaurantPhotoUrl.set(null);
      this.restaurantLocation.set(null);
      await this.loadApplications();
    } catch (error) {
      this.applicationError.set(this.i18n.errorMessage(error));
    } finally {
      this.applicationBusy.set(false);
    }
  }

  saveAddress() {
    const phone = this.auth.user()?.phone;
    if (!phone) {
      this.addressSaveFailed = true;
      return;
    }

    try {
      this.addresses.saveFor(phone, this.address);
      this.addressSaved = true;
      this.addressSaveFailed = false;
    } catch (error) {
      if (!(error instanceof DOMException)) throw error;
      this.addressSaveFailed = true;
      this.addressSaved = false;
    }
  }

  logout() {
    this.cart.clear();
    this.auth.logout();
    void this.router.navigateByUrl('/login', { replaceUrl: true });
  }
}
