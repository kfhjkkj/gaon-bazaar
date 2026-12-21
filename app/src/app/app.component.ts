import { Component, ChangeDetectionStrategy, computed, effect, inject, signal } from '@angular/core';
import { IonApp, IonRouterOutlet } from '@ionic/angular/standalone';
import { AuthService } from './core/auth.service';
import { TranslatePipe } from './core/i18n/translate.pipe';

@Component({
  selector: 'app-root',
  imports: [IonApp, IonRouterOutlet, TranslatePipe],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './app.component.html',
  styleUrl: './app.component.scss',
})
export class AppComponent {
  private auth = inject(AuthService);
  private welcomedUserId: number | null = null;
  readonly showWelcome = signal(false);
  readonly welcomeName = computed(() => this.auth.user()?.name?.trim() || this.auth.user()?.phone || '');

  constructor() {
    effect((onCleanup) => {
      const user = this.auth.user();
      if (!user) {
        this.welcomedUserId = null;
        this.showWelcome.set(false);
        return;
      }
      if (this.welcomedUserId === user.id) return;

      this.welcomedUserId = user.id;
      this.showWelcome.set(true);
      const timer = window.setTimeout(() => this.showWelcome.set(false), 2000);
      onCleanup(() => window.clearTimeout(timer));
    });
  }
}
