import { Routes } from '@angular/router';
import { authGuard, firstRunGuard, roleGuard } from './core/guards';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'home' },
  { path: 'language', loadComponent: () => import('./pages/language/language.page').then((m) => m.LanguagePage) },
  {
    path: 'login',
    canActivate: [firstRunGuard],
    loadComponent: () => import('./pages/login/login.page').then((m) => m.LoginPage),
  },
  { path: 'home', canActivate: [authGuard], loadComponent: () => import('./pages/home/home.page').then((m) => m.HomePage) },
  { path: 'shop/:id', canActivate: [authGuard], loadComponent: () => import('./pages/menu/menu.page').then((m) => m.MenuPage) },
  {
    path: 'checkout',
    canActivate: [authGuard],
    loadComponent: () => import('./pages/checkout/checkout.page').then((m) => m.CheckoutPage),
  },
  {
    path: 'order/:id',
    canActivate: [authGuard],
    loadComponent: () => import('./pages/track/track.page').then((m) => m.TrackPage),
  },
  {
    path: 'orders',
    canActivate: [authGuard],
    loadComponent: () => import('./pages/orders/orders.page').then((m) => m.OrdersPage),
  },
  {
    path: 'profile',
    canActivate: [authGuard],
    loadComponent: () => import('./pages/profile/profile.page').then((m) => m.ProfilePage),
  },
  {
    path: 'rider',
    canActivate: [roleGuard(['Rider', 'Admin'])],
    loadComponent: () => import('./pages/rider/rider.page').then((m) => m.RiderPage),
  },
  {
    path: 'owner',
    canActivate: [roleGuard(['ShopOwner', 'Admin'])],
    loadComponent: () => import('./pages/owner/owner.page').then((m) => m.OwnerPage),
  },
  {
    path: 'admin',
    canActivate: [roleGuard(['Admin'])],
    loadComponent: () => import('./pages/admin/admin.page').then((m) => m.AdminPage),
  },
  { path: '**', redirectTo: 'home' },
];
