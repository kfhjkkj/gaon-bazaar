import { Component, OnInit, inject, signal, ChangeDetectionStrategy } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { IonButton, IonButtons, IonContent, IonHeader, IonTitle, IonToggle, IonToolbar } from '@ionic/angular/standalone';
import { ApiService } from '../../core/api.service';
import { AuthService } from '../../core/auth.service';
import { AdminDashboard, PendingRestaurantApplication, PendingRiderPayout } from '../../core/models';
import { I18nService } from '../../core/i18n/i18n.service';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { LangSwitchComponent } from '../../shared/lang-switch/lang-switch.component';

@Component({
  selector: 'app-admin',
  imports: [IonContent, IonHeader, IonToolbar, IonTitle, IonButtons, IonButton, IonToggle, FormsModule, TranslatePipe, LangSwitchComponent],
  templateUrl: './admin.page.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrl: './admin.page.scss',
})
export class AdminPage implements OnInit {
  private api = inject(ApiService);
  private auth = inject(AuthService);
  private router = inject(Router);
  i18n = inject(I18nService);

  dashboard = signal<AdminDashboard | null>(null);
  applications = signal<PendingRestaurantApplication[]>([]);
  withdrawals = signal<PendingRiderPayout[]>([]);
  loading = signal(true);
  saving = signal(false);
  actionId = signal<number | null>(null);
  notice = signal('');
  error = signal('');

  ngOnInit() {
    void this.load();
  }

  async load() {
    this.loading.set(true);
    this.error.set('');
    try {
      const [dashboard, applications, withdrawals] = await Promise.all([
        this.api.adminDashboard(),
        this.api.pendingRestaurantApplications(),
        this.api.pendingRiderPayouts(),
      ]);
      this.dashboard.set(dashboard);
      this.applications.set(applications);
      this.withdrawals.set(withdrawals);
    } catch (e) {
      this.error.set(this.i18n.errorMessage(e));
    } finally {
      this.loading.set(false);
    }
  }

  async saveUpi() {
    const dashboard = this.dashboard();
    if (!dashboard) return;
    this.saving.set(true);
    this.error.set('');
    try {
      const settings = await this.api.updatePaymentSettings({
        upiEnabled: dashboard.settings.upiEnabled,
        merchantVpa: dashboard.settings.merchantVpa,
        merchantName: dashboard.settings.merchantName,
      });
      this.dashboard.set({ ...dashboard, settings });
    } catch (e) {
      this.error.set(this.i18n.errorMessage(e));
    } finally {
      this.saving.set(false);
    }
  }

  setUpiEnabled(enabled: boolean) {
    const dashboard = this.dashboard();
    if (dashboard) this.dashboard.set({ ...dashboard, settings: { ...dashboard.settings, upiEnabled: enabled } });
  }

  async reviewRestaurant(application: PendingRestaurantApplication, approve: boolean) {
    this.actionId.set(application.id);
    this.error.set('');
    this.notice.set('');
    try {
      if (approve) {
        const result = await this.api.approveRestaurantApplication(application.id);
        this.notice.set(result.ratingWarning ?? this.i18n.t('admin.applicationApproved'));
      } else {
        await this.api.rejectRestaurantApplication(application.id, '');
        this.notice.set(this.i18n.t('admin.applicationRejected'));
      }
      this.applications.set(this.applications().filter((item) => item.id !== application.id));
    } catch (e) {
      this.error.set(this.i18n.errorMessage(e));
    } finally {
      this.actionId.set(null);
    }
  }

  async reviewWithdrawal(withdrawal: PendingRiderPayout, paid: boolean) {
    this.actionId.set(withdrawal.id);
    this.error.set('');
    this.notice.set('');
    try {
      if (paid) {
        await this.api.markRiderPayoutPaid(withdrawal.id);
        this.notice.set(this.i18n.t('admin.withdrawalPaid'));
      } else {
        await this.api.rejectRiderPayout(withdrawal.id, '');
        this.notice.set(this.i18n.t('admin.withdrawalRejected'));
      }
      this.withdrawals.set(this.withdrawals().filter((item) => item.id !== withdrawal.id));
    } catch (e) {
      this.error.set(this.i18n.errorMessage(e));
    } finally {
      this.actionId.set(null);
    }
  }

  logout() {
    this.auth.logout();
    void this.router.navigateByUrl('/login', { replaceUrl: true });
  }
}
