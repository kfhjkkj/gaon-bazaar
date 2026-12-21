import { Component, OnInit, computed, inject, signal, ChangeDetectionStrategy } from '@angular/core';
import { RouterLink } from '@angular/router';
import { IonContent } from '@ionic/angular/standalone';
import { environment } from '../../../environments/environment';
import { ApiService } from '../../core/api.service';
import { TranslationKey } from '../../core/i18n/en';
import { I18nService } from '../../core/i18n/i18n.service';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { Shop, ShopKind } from '../../core/models';
import { KIND_COLOR, KIND_EMOJI } from '../../core/shop-kind';
import { BottomNavComponent } from '../../shared/bottom-nav/bottom-nav.component';
import { CartBarComponent } from '../../shared/cart-bar/cart-bar.component';
import { LangSwitchComponent } from '../../shared/lang-switch/lang-switch.component';
import { EmptyStateComponent } from '../../shared/empty-state/empty-state.component';
import { LoadStateComponent } from '../../shared/load-state/load-state.component';

type KindFilter = 'all' | ShopKind;

/** Shops ready in this many minutes or less count as fast. */
const FAST_MINUTES = 15;

/** Home: village name, search, category tiles and shop cards (like Zomato and Blinkit). */
@Component({
  selector: 'app-home',
  imports: [
    IonContent,
    RouterLink,
    TranslatePipe,
    LangSwitchComponent,
    LoadStateComponent,
    EmptyStateComponent,
    CartBarComponent,
    BottomNavComponent,
  ],
  templateUrl: './home.page.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrl: './home.page.scss',
})
export class HomePage implements OnInit {
  private api = inject(ApiService);
  private i18n = inject(I18nService);

  readonly villageName = environment.villageName;

  shops = signal<Shop[]>([]);
  loading = signal(true);
  error = signal('');
  selectedKind = signal<KindFilter>('all');
  query = signal('');
  onlyOpen = signal(false);
  onlyFast = signal(false);

  readonly filters: { value: KindFilter; labelKey: TranslationKey; emoji: string; color: string }[] = [
    { value: 'all', labelKey: 'filter.all', emoji: '🏪', color: '#EDE4F7' },
    { value: 'Restaurant', labelKey: 'filter.Restaurant', emoji: KIND_EMOJI.Restaurant, color: KIND_COLOR.Restaurant },
    { value: 'Grocery', labelKey: 'filter.Grocery', emoji: KIND_EMOJI.Grocery, color: KIND_COLOR.Grocery },
    { value: 'Sweets', labelKey: 'filter.Sweets', emoji: KIND_EMOJI.Sweets, color: KIND_COLOR.Sweets },
  ];

  /** Shops after category, search and quick filters. Open shops come first. Updates by itself when any input changes. */
  visibleShops = computed(() => {
    const kind = this.selectedKind();
    const text = this.query().trim().toLowerCase();
    const onlyOpen = this.onlyOpen();
    const onlyFast = this.onlyFast();
    return this.shops()
      .filter(
        (shop) =>
          (kind === 'all' || shop.kind === kind) &&
          (!text || shop.name.toLowerCase().includes(text)) &&
          (!onlyOpen || shop.isOpen) &&
          (!onlyFast || shop.prepMinutes <= FAST_MINUTES),
      )
      .sort((a, b) => Number(b.isOpen) - Number(a.isOpen));
  });

  /** Fastest ready time among shops that are open now, for the big headline. Empty when no shop is open. */
  fastestMinutes = computed(() => {
    const times = this.shops()
      .filter((shop) => shop.isOpen)
      .map((shop) => shop.prepMinutes);
    return times.length > 0 ? Math.min(...times) : 0;
  });

  openCount = computed(() => this.shops().filter((shop) => shop.isOpen).length);

  ngOnInit() {
    void this.loadShops();
  }

  async loadShops() {
    this.loading.set(true);
    this.error.set('');
    try {
      this.shops.set(await this.api.shops());
    } catch (e) {
      this.error.set(this.i18n.errorMessage(e));
    } finally {
      this.loading.set(false);
    }
  }

  kindKey(kind: ShopKind): TranslationKey {
    return `filter.${kind}`;
  }

  emojiOf(kind: ShopKind): string {
    return KIND_EMOJI[kind];
  }

  colorOf(kind: ShopKind): string {
    return KIND_COLOR[kind];
  }
}
