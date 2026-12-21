import { Component, OnDestroy, OnInit, inject, signal, ChangeDetectionStrategy } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { IonButton, IonButtons, IonContent, IonHeader, IonTitle, IonToggle, IonToolbar } from '@ionic/angular/standalone';
import { ApiService } from '../../core/api.service';
import { AuthService } from '../../core/auth.service';
import { I18nService } from '../../core/i18n/i18n.service';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { MenuItem, OrderStatus, PackUnit, Shop, ShopOrder } from '../../core/models';
import { ALL_PACK_SIZES } from '../../core/pack-sizes';
import { RealtimeService } from '../../core/realtime.service';
import { PushNotificationService } from '../../core/push-notification.service';
import { LangSwitchComponent } from '../../shared/lang-switch/lang-switch.component';
import { LoadStateComponent } from '../../shared/load-state/load-state.component';

interface EditableMenuItem extends MenuItem {
  priceDraft: number;
  mrpDraft: number | null;
  stockCountDraft: number | null;
  imageFile: File | null;
  packUnitDraft: PackUnit | '';
  packSizesDraft: string;
}

/** Shop owner panel: open/closed switch and the orders that need work. New orders beep. */
@Component({
  selector: 'app-owner',
  imports: [
    IonContent,
    IonHeader,
    IonToolbar,
    IonTitle,
    IonButtons,
    IonButton,
    IonToggle,
    FormsModule,
    DatePipe,
    TranslatePipe,
    LangSwitchComponent,
    LoadStateComponent,
  ],
  templateUrl: './owner.page.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrl: './owner.page.scss',
})
export class OwnerPage implements OnInit, OnDestroy {
  private api = inject(ApiService);
  private auth = inject(AuthService);
  private router = inject(Router);
  private live = inject(RealtimeService);
  private push = inject(PushNotificationService);
  i18n = inject(I18nService);

  shop = signal<Shop | null>(null);
  orders = signal<ShopOrder[]>([]);
  menuItems = signal<EditableMenuItem[]>([]);
  loading = signal(true);
  error = signal('');
  menuBusy = signal(false);
  menuImageBusy = signal(false);
  menuSaveId = signal<number | null>(null);
  menuSuccess = signal(false);
  itemName = '';
  itemBrand = '';
  itemCategory = '';
  itemPrice: number | null = null;
  itemMrp: number | null = null;
  itemUnit = '';
  itemStockCount: number | null = null;
  itemDiet: 'veg' | 'nonveg' | 'unspecified' = 'veg';
  itemPhoto: File | null = null;
  itemPackUnit: PackUnit | '' = '';
  itemPackSizes = '500,1000,2000';
  readonly packSizeOptions = ALL_PACK_SIZES;

  ngOnInit() {
    void this.start();
  }

  ngOnDestroy() {
    void this.live.disconnect();
  }

  /** Loads the owner's shop and orders, then listens for new orders. */
  async start() {
    this.loading.set(true);
    this.error.set('');
    void this.push.register().catch((error: unknown) => this.error.set(this.i18n.errorMessage(error)));
    try {
      this.shop.set(await this.api.myShop());
      await this.refreshOrders();
      await this.refreshMenu();
    } catch (e) {
      this.error.set(this.i18n.errorMessage(e));
      return;
    } finally {
      this.loading.set(false);
    }
    await this.listenForOrders();
  }

  async refreshOrders() {
    const shop = this.shop();
    if (shop) this.orders.set(await this.api.shopOrders(shop.id));
  }

  async refreshMenu() {
    const shop = this.shop();
    if (shop) {
      const { items } = await this.api.menu(shop.id);
      this.menuItems.set(
        items.map((item) => ({
          ...item,
          priceDraft: item.price,
          mrpDraft: item.mrp ?? null,
          stockCountDraft: item.stockCount,
          imageFile: null,
          packUnitDraft: item.packUnit ?? '',
          packSizesDraft: item.packSizes?.join(',') ?? '',
        })),
      );
    }
  }

  setItemPhoto(event: Event) {
    this.itemPhoto = (event.target as HTMLInputElement).files?.[0] ?? null;
  }

  setMenuItemPhoto(itemId: number, event: Event) {
    const imageFile = (event.target as HTMLInputElement).files?.[0] ?? null;
    this.menuItems.update((items) => items.map((item) => (item.id === itemId ? { ...item, imageFile } : item)));
  }

  async addMenuItem() {
    const shop = this.shop();
    if (!shop || !this.itemName.trim() || this.itemPrice === null || this.itemPrice <= 0) return;
    if (this.itemMrp !== null && this.itemMrp <= this.itemPrice) return;
    if (this.itemStockCount !== null && (!Number.isInteger(this.itemStockCount) || this.itemStockCount < 0)) return;
    if (this.itemPackUnit && !this.isValidPackSizes(this.itemPackSizes)) return;
    this.menuBusy.set(true);
    this.error.set('');
    this.menuSuccess.set(false);
    try {
      let photoUrl: string | null = null;
      if (this.itemPhoto) {
        this.menuImageBusy.set(true);
        photoUrl = (await this.api.uploadMenuImage(shop.id, this.itemPhoto)).url;
        this.menuImageBusy.set(false);
      }
      const isVeg = this.itemDiet === 'unspecified' ? null : this.itemDiet === 'veg';
      await this.api.addMenuItem(shop.id, {
        name: this.itemName.trim(),
        brand: this.itemBrand.trim() || null,
        category: this.itemCategory.trim() || null,
        price: this.itemPrice,
        mrp: this.itemMrp,
        unit: this.itemUnit.trim(),
        photoUrl,
        stockCount: this.itemStockCount,
        isVeg,
        packUnit: this.itemPackUnit || null,
        packSizes: this.itemPackUnit ? this.itemPackSizes.trim() : null,
      });
      this.itemName = '';
      this.itemBrand = '';
      this.itemCategory = '';
      this.itemPrice = null;
      this.itemMrp = null;
      this.itemUnit = '';
      this.itemStockCount = null;
      this.itemDiet = 'veg';
      this.itemPhoto = null;
      this.itemPackUnit = '';
      this.itemPackSizes = '500,1000,2000';
      this.menuSuccess.set(true);
      await this.refreshMenu();
    } catch (e) {
      this.error.set(this.i18n.errorMessage(e));
    } finally {
      this.menuBusy.set(false);
      this.menuImageBusy.set(false);
    }
  }

  async saveMenuItem(item: EditableMenuItem) {
    const shop = this.shop();
    if (!shop || !item.name.trim() || item.priceDraft <= 0 || !Number.isFinite(item.priceDraft)) return;
    if (item.mrpDraft !== null && item.mrpDraft <= item.priceDraft) return;
    if (item.stockCountDraft !== null && (!Number.isInteger(item.stockCountDraft) || item.stockCountDraft < 0)) return;
    if (item.packUnitDraft && !this.isValidPackSizes(item.packSizesDraft)) return;
    this.menuSaveId.set(item.id);
    this.error.set('');
    this.menuSuccess.set(false);
    try {
      let photoUrl = item.photoUrl;
      if (item.imageFile) {
        this.menuImageBusy.set(true);
        photoUrl = (await this.api.uploadMenuImage(shop.id, item.imageFile)).url;
      }
      await this.api.updateMenuItem(shop.id, item.id, {
        name: item.name.trim(),
        brand: item.brand?.trim() || null,
        category: item.category?.trim() || null,
        price: item.priceDraft,
        mrp: item.mrpDraft,
        unit: item.unit,
        photoUrl,
        stockCount: item.stockCountDraft,
        isAvailable: item.isAvailable,
        isVeg: item.isVeg,
        packUnit: item.packUnitDraft || null,
        packSizes: item.packUnitDraft ? item.packSizesDraft.trim() : null,
      });
      this.menuSuccess.set(true);
      await this.refreshMenu();
    } catch (e) {
      this.error.set(this.i18n.errorMessage(e));
    } finally {
      this.menuImageBusy.set(false);
      this.menuSaveId.set(null);
    }
  }

  async toggleMenuAvailability(item: EditableMenuItem) {
    this.menuSaveId.set(item.id);
    this.error.set('');
    try {
      await this.api.setMenuItemAvailability(item.id, !item.isAvailable);
      await this.refreshMenu();
    } catch (e) {
      this.error.set(this.i18n.errorMessage(e));
    } finally {
      this.menuSaveId.set(null);
    }
  }

  async changeStatus(order: ShopOrder, status: OrderStatus) {
    this.push.stopRinging();
    this.error.set('');
    try {
      await this.api.setStatus(order.id, status);
      await this.refreshOrders();
    } catch (e) {
      this.error.set(this.i18n.errorMessage(e));
    }
  }

  async setOpen(isOpen: boolean) {
    const shop = this.shop();
    if (!shop || shop.isOpen === isOpen) return;
    try {
      await this.api.setShopOpen(shop.id, isOpen);
      this.shop.set({ ...shop, isOpen });
    } catch (e) {
      this.error.set(this.i18n.errorMessage(e));
    }
  }

  logout() {
    this.auth.logout();
    void this.router.navigateByUrl('/login', { replaceUrl: true });
  }

  isValidPackSizes(value: string): boolean {
    const sizes = value.split(',').map((size) => Number(size.trim()));
    return (
      sizes.length > 0 &&
      sizes.every((size) => Number.isInteger(size) && this.packSizeOptions.includes(size)) &&
      new Set(sizes).size === sizes.length
    );
  }

  /** Live updates are a bonus: if they fail, the list still refreshes after every action. */
  private async listenForOrders() {
    const shop = this.shop();
    if (!shop) return;
    try {
      await this.live.joinShop(shop.id);
      await this.live.on('NewOrder', () => {
        this.push.ringLocally();
        void this.refreshOrders();
      });
      await this.live.on('OrderStatusChanged', () => void this.refreshOrders());
    } catch {
      /* ignore */
    }
  }
}
