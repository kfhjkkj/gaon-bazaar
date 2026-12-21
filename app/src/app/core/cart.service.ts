import { Injectable, computed, signal } from '@angular/core';
import { MenuItem } from './models';
import { packPrice } from './pack-sizes';

export interface CartLine {
  item: MenuItem;
  /** Pack size in grams or ml for items sold in packs, otherwise null. */
  size: number | null;
  qty: number;
}

/** Highest quantity of one line in an order. The API enforces the same limit. */
export const MAX_QUANTITY = 20;

/** Price of one unit of a cart line (one pack for items sold by weight). */
export function linePrice(line: CartLine): number {
  return packPrice(line.item.price, line.size);
}

/** The shopping cart. It holds items from one shop at a time. A line is an item plus an optional pack size. */
@Injectable({ providedIn: 'root' })
export class CartService {
  readonly shopId = signal<number | null>(null);
  readonly shopName = signal('');
  readonly lines = signal<CartLine[]>([]);

  readonly count = computed(() => this.lines().reduce((n, line) => n + line.qty, 0));
  readonly total = computed(() => this.lines().reduce((sum, line) => sum + linePrice(line) * line.qty, 0));

  /** How many of this item (in this pack size) are in the cart. 0 if none. */
  quantityOf(itemId: number, size: number | null = null): number {
    return this.find(itemId, size)?.qty ?? 0;
  }

  /** How many of this item are in the cart in all pack sizes together. */
  quantityOfItem(itemId: number): number {
    return this.lines()
      .filter((line) => line.item.id === itemId)
      .reduce((n, line) => n + line.qty, 0);
  }

  /** Adds one. Starting with a different shop empties the old cart first. */
  add(shopId: number, shopName: string, item: MenuItem, size: number | null = null) {
    if (this.shopId() !== null && this.shopId() !== shopId) this.clear();
    this.shopId.set(shopId);
    this.shopName.set(shopName);

    if (this.quantityOf(item.id, size) > 0) {
      this.increment(item.id, size);
    } else {
      this.lines.update((lines) => [...lines, { item, size, qty: 1 }]);
    }
  }

  increment(itemId: number, size: number | null = null) {
    this.lines.update((lines) =>
      lines.map((line) => {
        if (!this.isLine(line, itemId, size)) return line;
        const stockLimit = line.item.packUnit ? MAX_QUANTITY : line.item.stockCount ?? MAX_QUANTITY;
        const limit = Math.min(MAX_QUANTITY, stockLimit);
        return line.qty < limit ? { ...line, qty: line.qty + 1 } : line;
      }),
    );
  }

  /** Removes one. When the last item goes, the cart is empty again. */
  decrement(itemId: number, size: number | null = null) {
    this.lines.update((lines) =>
      lines
        .map((line) => (this.isLine(line, itemId, size) ? { ...line, qty: line.qty - 1 } : line))
        .filter((line) => line.qty > 0),
    );
    if (this.lines().length === 0) this.clear();
  }

  syncFromMenu(items: MenuItem[]) {
    const currentItems = new Map(items.map((item) => [item.id, item]));
    let priceChanged = false;
    let stockChanged = false;
    let itemsRemoved = false;

    const refreshedLines = this.lines().flatMap((line) => {
      const item = currentItems.get(line.item.id);
      if (!item || !item.isAvailable) {
        itemsRemoved = true;
        return [];
      }

      const sellsByPack = item.packUnit === 'Weight' || item.packUnit === 'Volume';
      const invalidPack = sellsByPack
        ? line.size === null || !item.packSizes?.includes(line.size)
        : line.size !== null;
      if (invalidPack) {
        itemsRemoved = true;
        return [];
      }

      let quantity = line.qty;
      if (!sellsByPack && item.stockCount !== null && quantity > item.stockCount) {
        quantity = item.stockCount;
        stockChanged = true;
      }
      if (quantity <= 0) {
        itemsRemoved = true;
        return [];
      }
      if (item.price !== line.item.price) priceChanged = true;
      return [{ ...line, item, qty: quantity }];
    });

    this.lines.set(refreshedLines);
    if (refreshedLines.length === 0) this.clear();
    return { priceChanged, stockChanged, itemsRemoved };
  }

  clear() {
    this.lines.set([]);
    this.shopId.set(null);
    this.shopName.set('');
  }

  private find(itemId: number, size: number | null) {
    return this.lines().find((line) => this.isLine(line, itemId, size));
  }

  private isLine(line: CartLine, itemId: number, size: number | null) {
    return line.item.id === itemId && line.size === size;
  }
}
