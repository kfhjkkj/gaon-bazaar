import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';
import { environment } from '../../environments/environment';
import {
  MenuResponse,
  OrderDetail,
  OrderStatus,
  OrderSummary,
  OrderType,
  PackUnit,
  PaymentMethod,
  RiderBoard,
  Shop,
  ShopOrder,
  AdminDashboard,
  PlatformSettings,
  RestaurantApplicationSummary,
  PendingRestaurantApplication,
  RiderEarnings,
  RiderFeedbackSummary,
  PendingRiderPayout,
} from './models';

export interface CreateOrderBody {
  shopId: number;
  orderType: OrderType;
  paymentMethod: PaymentMethod;
  deliveryAddress: string | null;
  deliveryLatitude: number | null;
  deliveryLongitude: number | null;
  note: string | null;
  bagRequested: boolean;
  cutleryRequested: boolean;
  items: { menuItemId: number; quantity: number; size: number | null; expectedUnitPrice: number }[];
}

@Injectable({ providedIn: 'root' })
export class ApiService {
  private http = inject(HttpClient);
  private api = `${environment.apiBase}/api`;

  shops() {
    return firstValueFrom(this.http.get<Shop[]>(`${this.api}/shops`));
  }

  menu(shopId: number) {
    return firstValueFrom(this.http.get<MenuResponse>(`${this.api}/shops/${shopId}/menu`));
  }

  createOrder(body: CreateOrderBody) {
    return firstValueFrom(
      this.http.post<{ id: number; grandTotal: number; upiUri: string | null; merchantVpa: string | null }>(
        `${this.api}/orders`,
        body,
      ),
    );
  }

  myOrders() {
    return firstValueFrom(this.http.get<OrderSummary[]>(`${this.api}/orders/mine`));
  }

  order(id: number) {
    return firstValueFrom(this.http.get<OrderDetail>(`${this.api}/orders/${id}`));
  }

  setStatus(orderId: number, status: OrderStatus) {
    return firstValueFrom(this.http.put(`${this.api}/orders/${orderId}/status`, { status }));
  }

  confirmDemoUpi(orderId: number) {
    return firstValueFrom(this.http.post(`${this.api}/orders/${orderId}/demo/confirm-upi`, {}));
  }

  // Rider
  riderDeliveries() {
    return firstValueFrom(this.http.get<RiderBoard>(`${this.api}/rider/deliveries`));
  }

  // Shop owner
  myShop() {
    return firstValueFrom(this.http.get<Shop>(`${this.api}/my/shop`));
  }

  shopOrders(shopId: number) {
    return firstValueFrom(this.http.get<ShopOrder[]>(`${this.api}/shops/${shopId}/orders`));
  }

  setShopOpen(shopId: number, isOpen: boolean) {
    return firstValueFrom(this.http.put(`${this.api}/shops/${shopId}/open`, { isOpen }));
  }

  adminDashboard() {
    return firstValueFrom(this.http.get<AdminDashboard>(`${this.api}/admin/dashboard`));
  }

  updatePaymentSettings(settings: Pick<PlatformSettings, 'upiEnabled' | 'merchantVpa' | 'merchantName'>) {
    return firstValueFrom(this.http.put<PlatformSettings>(`${this.api}/admin/payment-settings`, settings));
  }

  applyForRestaurant(application: {
    name: string;
    description: string;
    addressText: string;
    photoUrl: string | null;
    googlePlaceId: string;
    latitude: number | null;
    longitude: number | null;
  }) {
    return firstValueFrom(this.http.post<{ id: number; status: string }>(`${this.api}/shops/applications`, application));
  }

  myRestaurantApplications() {
    return firstValueFrom(this.http.get<RestaurantApplicationSummary[]>(`${this.api}/shops/applications/mine`));
  }

  uploadApplicationImage(file: File) {
    const form = new FormData();
    form.append('image', file);
    return firstValueFrom(this.http.post<{ url: string }>(`${this.api}/shops/application-images`, form));
  }

  pendingRestaurantApplications() {
    return firstValueFrom(this.http.get<PendingRestaurantApplication[]>(`${this.api}/admin/restaurant-applications/pending`));
  }

  approveRestaurantApplication(id: number) {
    return firstValueFrom(
      this.http.post<{ id: number; shopId: number; ratingWarning: string | null }>(
        `${this.api}/admin/restaurant-applications/${id}/approve`,
        {},
      ),
    );
  }

  rejectRestaurantApplication(id: number, note: string) {
    return firstValueFrom(this.http.post(`${this.api}/admin/restaurant-applications/${id}/reject`, { note }));
  }

  addMenuItem(
    shopId: number,
    item: {
      name: string;
      brand: string | null;
      category: string | null;
      price: number;
      mrp: number | null;
      unit: string;
      photoUrl: string | null;
      stockCount: number | null;
      isVeg: boolean | null;
      packUnit: PackUnit | null;
      packSizes: string | null;
    },
  ) {
    return firstValueFrom(this.http.post<{ id: number }>(`${this.api}/shops/${shopId}/menu`, item));
  }

  updateMenuItem(
    shopId: number,
    itemId: number,
    item: {
      name: string;
      brand: string | null;
      category: string | null;
      price: number;
      mrp: number | null;
      unit: string | null;
      photoUrl: string | null;
      stockCount: number | null;
      isAvailable: boolean;
      isVeg: boolean | null;
      packUnit: PackUnit | null;
      packSizes: string | null;
    },
  ) {
    return firstValueFrom(this.http.put(`${this.api}/shops/${shopId}/menu/${itemId}`, item));
  }

  setMenuItemAvailability(itemId: number, isAvailable: boolean) {
    return firstValueFrom(this.http.put(`${this.api}/menu-items/${itemId}/availability`, { isAvailable }));
  }

  uploadMenuImage(shopId: number, file: File) {
    const form = new FormData();
    form.append('image', file);
    return firstValueFrom(this.http.post<{ url: string }>(`${this.api}/shops/${shopId}/menu-images`, form));
  }

  registerPushToken(token: string) {
    return firstValueFrom(this.http.post(`${this.api}/devices/push-token`, { token }));
  }

  updateRiderLocation(latitude: number, longitude: number, isOnline = true) {
    return firstValueFrom(this.http.put(`${this.api}/rider/location`, { latitude, longitude, isOnline }));
  }

  declineRiderDelivery(orderId: number) {
    return firstValueFrom(
      this.http.post<{ declined: boolean; reassigned: boolean }>(`${this.api}/rider/deliveries/${orderId}/decline`, {}),
    );
  }

  riderEarnings() {
    return firstValueFrom(this.http.get<RiderEarnings>(`${this.api}/rider/earnings`));
  }

  requestRiderWithdrawal(amount: number, upiId: string) {
    return firstValueFrom(this.http.post(`${this.api}/rider/withdrawals`, { amount, upiId }));
  }

  riderFeedback() {
    return firstValueFrom(this.http.get<RiderFeedbackSummary>(`${this.api}/rider/feedback/mine`));
  }

  submitRiderFeedback(orderId: number, rating: number, comment: string) {
    return firstValueFrom(this.http.post(`${this.api}/orders/${orderId}/rider-feedback`, { rating, comment }));
  }

  pendingRiderPayouts() {
    return firstValueFrom(this.http.get<PendingRiderPayout[]>(`${this.api}/admin/withdrawals/pending`));
  }

  markRiderPayoutPaid(id: number) {
    return firstValueFrom(this.http.put(`${this.api}/admin/withdrawals/${id}/paid`, {}));
  }

  rejectRiderPayout(id: number, note: string) {
    return firstValueFrom(this.http.put(`${this.api}/admin/withdrawals/${id}/reject`, { note }));
  }
}
