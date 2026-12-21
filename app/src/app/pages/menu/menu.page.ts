import { Component, OnInit, computed, inject, signal, ChangeDetectionStrategy } from '@angular/core';
import { DatePipe } from '@angular/common';
import { ActivatedRoute } from '@angular/router';
import { IonBackButton, IonButton, IonContent } from '@ionic/angular/standalone';
import { ApiService } from '../../core/api.service';
import { CartService } from '../../core/cart.service';
import { I18nService } from '../../core/i18n/i18n.service';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { openDirections } from '../../core/maps';
import { MenuItem, MenuResponse, ShopKind } from '../../core/models';
import { TranslationKey } from '../../core/i18n/en';
import { KIND_COLOR, KIND_EMOJI } from '../../core/shop-kind';
import { CartBarComponent } from '../../shared/cart-bar/cart-bar.component';
import { LoadStateComponent } from '../../shared/load-state/load-state.component';
import { isPack } from '../../core/pack-sizes';
import { PackSizeSheetComponent } from '../../shared/pack-size-sheet/pack-size-sheet.component';
import { QuantityStepperComponent } from '../../shared/quantity-stepper/quantity-stepper.component';

/** One shop: its details and menu. Customers add items to the cart here. */
@Component({
  selector: 'app-menu',
  imports: [
    IonContent,
    IonBackButton,
    IonButton,
    DatePipe,
    TranslatePipe,
    LoadStateComponent,
    CartBarComponent,
    QuantityStepperComponent,
    PackSizeSheetComponent,
  ],
  templateUrl: './menu.page.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrl: './menu.page.scss',
})
export class MenuPage implements OnInit {
  private route = inject(ActivatedRoute);
  private api = inject(ApiService);
  i18n = inject(I18nService);
  cart = inject(CartService);

  data = signal<MenuResponse | null>(null);
  loading = signal(true);
  error = signal('');

  /** Emoji and colour of the top picture, chosen by shop type. */
  heroEmoji = computed(() => KIND_EMOJI[this.data()?.shop.kind ?? 'Restaurant']);
  heroColor = computed(() => KIND_COLOR[this.data()?.shop.kind ?? 'Restaurant']);

  /** Grocery and sweets show as a photo grid (like Blinkit), restaurants as a list (like Zomato). */
  isGrid = computed(() => (this.data()?.shop.kind ?? 'Restaurant') !== 'Restaurant');
  isGrocery = computed(() => this.data()?.shop.kind === 'Grocery');

  /** All, only veg or only non-veg. Items with no veg setting (like grocery) show under All only. */
  diet = signal<'all' | 'veg' | 'nonveg'>('all');
  categoryFilter = signal('all');
  brandFilter = signal('all');
  searchTerm = signal('');

  categories = computed(() =>
    [...new Set((this.data()?.items ?? []).map((item) => item.category).filter((value): value is string => !!value))].sort(),
  );

  brands = computed(() => {
    const category = this.categoryFilter();
    const items = (this.data()?.items ?? []).filter((item) => category === 'all' || item.category === category);
    return [...new Set(items.map((item) => item.brand).filter((value): value is string => !!value))].sort();
  });

  /** The veg filter is shown only when at least one item says whether it is veg. */
  hasDietInfo = computed(() => (this.data()?.items ?? []).some((item) => item.isVeg !== null && item.isVeg !== undefined));

  visibleItems = computed(() => {
    const category = this.categoryFilter();
    const brand = this.brandFilter();
    const query = this.searchTerm().trim().toLocaleLowerCase();
    return (this.data()?.items ?? []).filter((item) => {
      if (category !== 'all' && item.category !== category) return false;
      if (brand !== 'all' && item.brand !== brand) return false;
      if (query && !`${item.name} ${item.brand ?? ''} ${item.category ?? ''}`.toLocaleLowerCase().includes(query)) {
        return false;
      }
      if (this.diet() === 'veg' && item.isVeg !== true) return false;
      if (this.diet() === 'nonveg' && item.isVeg !== false) return false;
      return true;
    });
  });

  kindKey(kind: ShopKind): TranslationKey {
    return `filter.${kind}`;
  }

  categoryLabel(category: string): string {
    const labels: Record<string, TranslationKey> = {
      'Milk & Dairy': 'grocery.categoryMilk',
      'Edible Oils': 'grocery.categoryOils',
      'Rice & Basmati': 'grocery.categoryRice',
      'Dals & Pulses': 'grocery.categoryDals',
      'Atta & Flour': 'grocery.categoryFlour',
    };
    const key = labels[category];
    return key ? this.i18n.t(key) : category;
  }

  selectCategory(category: string) {
    this.categoryFilter.set(category);
    this.brandFilter.set('all');
  }

  setSearch(event: Event) {
    this.searchTerm.set((event.target as HTMLInputElement).value);
  }

  ngOnInit() {
    void this.loadMenu();
  }

  async loadMenu() {
    const shopId = Number(this.route.snapshot.paramMap.get('id'));
    this.loading.set(true);
    this.error.set('');
    try {
      this.data.set(await this.api.menu(shopId));
    } catch (e) {
      this.error.set(this.i18n.errorMessage(e));
    } finally {
      this.loading.set(false);
    }
  }

  /** The item whose pack-size sheet is open (items sold by weight), or null. */
  sheetItem = signal<MenuItem | null>(null);

  isPack = isPack;

  discountPercent(item: MenuItem): number | null {
    if (item.mrp == null || item.mrp <= item.price) return null;
    return Math.round(((item.mrp - item.price) / item.mrp) * 100);
  }

  /** Label after the price of an item sold in packs: per kg, or per litre for oil and milk. */
  perUnitKey(item: MenuItem): TranslationKey {
    return item.packUnit === 'Volume' ? 'menu.perLitre' : 'menu.perKg';
  }

  /** Button text for items sold by weight: "Choose size", or how many are already in the cart. */
  sizeButtonText(item: MenuItem): string {
    const n = this.cart.quantityOfItem(item.id);
    return n > 0 ? this.i18n.t('menu.addedCount', { n }) : this.i18n.t('menu.chooseSize');
  }

  addPack(size: number) {
    const item = this.sheetItem();
    const shop = this.data()?.shop;
    if (item && shop) this.cart.add(shop.id, shop.name, item, size);
  }

  addToCart(item: MenuItem) {
    const shop = this.data()?.shop;
    if (shop) this.cart.add(shop.id, shop.name, item);
  }

  showDirections() {
    const shop = this.data()?.shop;
    if (shop) openDirections(shop.latitude, shop.longitude, shop.addressText);
  }
}
