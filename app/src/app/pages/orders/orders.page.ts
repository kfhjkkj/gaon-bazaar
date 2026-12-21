import { Component, OnInit, inject, signal, ChangeDetectionStrategy } from '@angular/core';
import { DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { IonBackButton, IonButtons, IonContent, IonHeader, IonTitle, IonToolbar } from '@ionic/angular/standalone';
import { ApiService } from '../../core/api.service';
import { I18nService } from '../../core/i18n/i18n.service';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { OrderSummary } from '../../core/models';
import { STATUS_EMOJI } from '../../core/status-emoji';
import { BottomNavComponent } from '../../shared/bottom-nav/bottom-nav.component';
import { EmptyStateComponent } from '../../shared/empty-state/empty-state.component';
import { LoadStateComponent } from '../../shared/load-state/load-state.component';

/** The customer's past and current orders. */
@Component({
  selector: 'app-orders',
  imports: [
    IonContent,
    IonHeader,
    IonToolbar,
    IonTitle,
    IonButtons,
    IonBackButton,
    RouterLink,
    DatePipe,
    TranslatePipe,
    LoadStateComponent,
    EmptyStateComponent,
    BottomNavComponent,
  ],
  templateUrl: './orders.page.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrl: './orders.page.scss',
})
export class OrdersPage implements OnInit {
  private api = inject(ApiService);
  i18n = inject(I18nService);

  orders = signal<OrderSummary[]>([]);
  emojiOf = (status: OrderSummary['status']) => STATUS_EMOJI[status];
  loading = signal(true);
  error = signal('');

  ngOnInit() {
    void this.loadOrders();
  }

  async loadOrders() {
    this.loading.set(true);
    this.error.set('');
    try {
      this.orders.set(await this.api.myOrders());
    } catch (e) {
      this.error.set(this.i18n.errorMessage(e));
    } finally {
      this.loading.set(false);
    }
  }
}
