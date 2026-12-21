import { MenuItem } from './models';

/** All pack sizes in grams or ml. An item offers some or all of them. The API uses the same list. */
export const ALL_PACK_SIZES = [250, 500, 1000, 2000, 5000, 10000, 25000, 50000];

/** Is this item sold in packs (dal, rice, oil...) instead of one by one? */
export function isPack(item: MenuItem): boolean {
  return item.packUnit !== null && item.packUnit !== undefined;
}

/** The pack sizes this item offers, for example [500, 1000] for salt. */
export function packSizesOf(item: MenuItem): number[] {
  return item.packSizes && item.packSizes.length > 0 ? item.packSizes : ALL_PACK_SIZES;
}

/**
 * Price of one pack. For items sold in packs, the item's price is per kg (or per litre) and size is the
 * pack size in grams (or ml). For other items size is null and the price is used as it is.
 */
export function packPrice(price: number, size: number | null): number {
  return size === null ? price : Math.round(((price * size) / 1000) * 100) / 100;
}
