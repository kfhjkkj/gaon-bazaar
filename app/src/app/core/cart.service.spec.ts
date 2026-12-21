import { CartService } from './cart.service';
import { MenuItem } from './models';

function menuItem(overrides: Partial<MenuItem> = {}): MenuItem {
  return {
    id: 1,
    name: 'Paneer',
    price: 240,
    unit: '500 g',
    photoUrl: null,
    isAvailable: true,
    stockCount: null,
    priceUpdatedAt: '2026-12-09T00:00:00Z',
    isVeg: true,
    ...overrides,
  };
}

describe('CartService menu refresh', () => {
  it('updates cart prices and caps quantities to available stock', () => {
    const cart = new CartService();
    cart.add(10, 'Restaurant', menuItem());
    cart.increment(1);

    const result = cart.syncFromMenu([menuItem({ price: 260, stockCount: 1 })]);

    expect(result.priceChanged).toBeTrue();
    expect(result.stockChanged).toBeTrue();
    expect(cart.lines()[0].item.price).toBe(260);
    expect(cart.lines()[0].qty).toBe(1);
    expect(cart.total()).toBe(260);
  });

  it('removes items that are no longer available from the cart', () => {
    const cart = new CartService();
    cart.add(10, 'Restaurant', menuItem());

    const result = cart.syncFromMenu([menuItem({ isAvailable: false })]);

    expect(result.itemsRemoved).toBeTrue();
    expect(cart.count()).toBe(0);
    expect(cart.shopId()).toBeNull();
  });
});
