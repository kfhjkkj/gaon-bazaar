import { Injectable } from '@angular/core';

const ADDRESS_KEY_PREFIX = 'gb_delivery_address:';

@Injectable({ providedIn: 'root' })
export class CustomerAddressService {
  getFor(phone: string | null | undefined): string {
    if (!phone) return '';
    return localStorage.getItem(this.keyFor(phone)) ?? '';
  }

  saveFor(phone: string, address: string): void {
    const key = this.keyFor(phone);
    const value = address.trim();

    if (value) {
      localStorage.setItem(key, value);
    } else {
      localStorage.removeItem(key);
    }
  }

  private keyFor(phone: string): string {
    return `${ADDRESS_KEY_PREFIX}${phone}`;
  }
}
