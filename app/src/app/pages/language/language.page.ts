import { Component, inject, ChangeDetectionStrategy } from '@angular/core';
import { Router } from '@angular/router';
import { IonButton, IonContent } from '@ionic/angular/standalone';
import { AuthService } from '../../core/auth.service';
import { I18nService, Lang } from '../../core/i18n/i18n.service';
import { TranslatePipe } from '../../core/i18n/translate.pipe';

/**
 * First launch: the user picks Hindi or English. The choice is saved, so this screen shows only once.
 * The two headings are written in both languages on purpose, because the user has not chosen yet.
 */
@Component({
  selector: 'app-language',
  imports: [IonContent, IonButton, TranslatePipe],
  templateUrl: './language.page.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrl: './language.page.scss',
})
export class LanguagePage {
  private router = inject(Router);
  private auth = inject(AuthService);
  i18n = inject(I18nService);

  readonly options: { code: Lang; name: string; other: string }[] = [
    { code: 'hi', name: 'हिंदी', other: 'Hindi' },
    { code: 'en', name: 'English', other: 'अंग्रेज़ी' },
  ];

  /** Saves the language shown as selected (Hindi if the user never tapped) and moves on. */
  async continue() {
    this.i18n.setLang(this.i18n.lang());
    await this.router.navigateByUrl(this.auth.loggedIn() ? '/home' : '/login', { replaceUrl: true });
  }
}
