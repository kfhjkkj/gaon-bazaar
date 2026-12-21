export type Role = 'Customer' | 'ShopOwner' | 'Rider' | 'Admin';
export type ShopKind = 'Restaurant' | 'Grocery' | 'Sweets';
export type PackUnit = 'Weight' | 'Volume';
export type OrderType = 'Pickup' | 'Delivery';
export type PaymentMethod = 'Upi' | 'Cash';

export type OrderStatus =
  | 'Placed'
  | 'Accepted'
  | 'Preparing'
  | 'Ready'
  | 'RiderAssigned'
  | 'PickedUp'
  | 'Delivered'
  | 'Collected'
  | 'Rejected'
  | 'Cancelled';

export interface Me {
  id: number;
  name: string | null;
  phone: string;
  role: Role;
}

export interface Shop {
  id: number;
  name: string;
  kind: ShopKind;
  description: string | null;
  addressText: string | null;
  photoUrl: string | null;
  googleRating: number | null;
  googleRatingsCount: number | null;
  googleMapsUrl: string | null;
  latitude: number | null;
  longitude: number | null;
  isOpen: boolean;
  prepMinutes: number;
}

export interface MenuItem {
  id: number;
  name: string;
  brand?: string | null;
  category?: string | null;
  price: number;
  mrp?: number | null;
  unit: string | null;
  photoUrl: string | null;
  isAvailable: boolean;
  stockCount: number | null;
  priceUpdatedAt: string;
  /** true = veg, false = non-veg, null = not set. */
  isVeg: boolean | null;
  /** null = normal item. Weight or Volume = sold in packs, and the price is per kg or per litre. */
  packUnit?: PackUnit | null;
  /** Pack sizes in grams or ml, for example [500, 1000]. */
  packSizes?: number[];
}

/** A delivery shown on the rider screen. The customer's name and phone are filled only for deliveries the rider has taken. */
export interface RiderDelivery {
  id: number;
  status: OrderStatus;
  grandTotal: number;
  deliveryFee: number;
  riderFee: number;
  deliveryDistanceKm: number | null;
  paymentMethod: PaymentMethod;
  deliveryAddress: string | null;
  note: string | null;
  itemCount: number;
  shopName: string;
  shopAddress: string | null;
  shopLatitude: number | null;
  shopLongitude: number | null;
  customerName: string | null;
  customerPhone: string | null;
}

export interface RiderBoard {
  available: RiderDelivery[];
  mine: RiderDelivery[];
  deliveredToday: number;
}

export interface MenuResponse {
  shop: Shop;
  items: MenuItem[];
}

export interface OrderSummary {
  id: number;
  shopId: number;
  orderType: OrderType;
  status: OrderStatus;
  grandTotal: number;
  createdAt: string;
}

export interface OrderDetail {
  id: number;
  status: OrderStatus;
  orderType: OrderType;
  paymentMethod: PaymentMethod;
  paymentStatus: string;
  itemsTotal: number;
  deliveryFee: number;
  platformFee: number;
  bagFee: number;
  bagRequested: boolean;
  cutleryRequested: boolean;
  hasRiderFeedback: boolean;
  grandTotal: number;
  deliveryAddress: string | null;
  deliveryLatitude: number | null;
  deliveryLongitude: number | null;
  riderLocation: { latitude: number; longitude: number; updatedAt: string } | null;
  note: string | null;
  createdAt: string;
  items: { name: string; unitPrice: number; quantity: number; photoUrl: string | null }[];
  shop: { id: number; name: string; addressText: string | null; latitude: number | null; longitude: number | null } | null;
}

export interface RestaurantApplicationSummary {
  id: number;
  name: string;
  status: 'Pending' | 'Approved' | 'Rejected';
  reviewNote: string | null;
  submittedAt: string;
  reviewedAt: string | null;
  shopId: number | null;
}

export interface PendingRestaurantApplication extends RestaurantApplicationSummary {
  description: string | null;
  addressText: string | null;
  photoUrl: string | null;
  googlePlaceId: string | null;
  ownerName: string | null;
  ownerPhone: string;
}

export interface RiderFeedbackSummary {
  averageRating: number | null;
  feedbackCount: number;
  recent: { rating: number; comment: string | null; createdAt: string }[];
}

export interface RiderEarnings {
  earned: number;
  pending: number;
  withdrawn: number;
  available: number;
  payouts: {
    id: number;
    amount: number;
    upiId: string;
    status: 'Pending' | 'Paid' | 'Rejected';
    adminNote: string | null;
    requestedAt: string;
    reviewedAt: string | null;
  }[];
}

export interface PendingRiderPayout {
  id: number;
  amount: number;
  upiId: string;
  requestedAt: string;
  riderName: string | null;
  riderPhone: string;
}

export interface ShopOrder {
  id: number;
  status: OrderStatus;
  orderType: OrderType;
  grandTotal: number;
  note: string | null;
  createdAt: string;
  commissionPct: number;
  commissionAmount: number;
  bagRequested: boolean;
  cutleryRequested: boolean;
  items: { name: string; quantity: number }[];
}

export interface PlatformSettings {
  id: number;
  upiEnabled: boolean;
  merchantVpa: string;
  merchantName: string;
  platformFee: number;
  bagFee: number;
  foodCommissionPct: number;
}

export interface AdminDashboard {
  totalOrders: number;
  completedOrders: number;
  grossSales: number;
  customerCollected: number;
  platformFeeEarnings: number;
  foodCommissionEarnings: number;
  bagFeeEarnings: number;
  ownerAccountCredit: number;
  settings: PlatformSettings;
}
