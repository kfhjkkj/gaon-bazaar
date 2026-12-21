import { Pipe, PipeTransform, inject } from '@angular/core';
import { TranslationKey } from './en';
import { I18nService, TranslateParams } from './i18n.service';

/**
 * Use in templates:  {{ 'home.todayShops' | t }}   or   {{ 'cart.bar' | t: { count: 3, total: 120 } }}
 * The key is type-checked, so a typo fails the build. The pipe is impure on purpose:
 * it must re-run when the language changes.
 */
@Pipe({ name: 't', standalone: true, pure: false })
export class TranslatePipe implements PipeTransform {
  private i18n = inject(I18nService);

  transform(key: TranslationKey, params?: TranslateParams): string {
    return this.i18n.t(key, params);
  }
}
