import { Component, inject, signal, ChangeDetectionStrategy } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { IonButton, IonContent, IonSpinner } from '@ionic/angular/standalone';
import { AuthService } from '../../core/auth.service';
import { I18nService } from '../../core/i18n/i18n.service';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { Role } from '../../core/models';
import { LangSwitchComponent } from '../../shared/lang-switch/lang-switch.component';

/** Login with mobile number and OTP. Two steps: enter phone, then enter the OTP. */
@Component({
  selector: 'app-login',
  imports: [IonContent, IonButton, IonSpinner, FormsModule, TranslatePipe, LangSwitchComponent],
  templateUrl: './login.page.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrl: './login.page.scss',
})
export class LoginPage {
  private auth = inject(AuthService);
  private router = inject(Router);
  private i18n = inject(I18nService);

  step = signal<'phone' | 'code'>('phone');
  busy = signal(false);
  error = signal('');
  selectedRole = signal<Role>('Customer');

  // Plain fields because they are bound with [(ngModel)].
  phone = '';
  name = '';
  code = '';

  async sendOtp() {
    this.busy.set(true);
    this.error.set('');
    try {
      await this.auth.sendOtp(this.phone);
      this.step.set('code');
    } catch (e) {
      this.error.set(this.i18n.errorMessage(e));
    } finally {
      this.busy.set(false);
    }
  }

  async verifyOtp() {
    this.busy.set(true);
    this.error.set('');
    try {
      const user = await this.auth.verifyOtp(this.phone, this.code, this.name, this.selectedRole());
      await this.router.navigateByUrl(this.homeFor(user.role), { replaceUrl: true });
    } catch (e) {
      this.error.set(this.i18n.errorMessage(e));
    } finally {
      this.busy.set(false);
    }
  }

  /** Where each kind of user lands after login. */
  private homeFor(role: Role): string {
    if (role === 'ShopOwner') return '/owner';
    if (role === 'Rider') return '/rider';
    if (role === 'Admin') return '/admin';
    return '/home';
  }
}
