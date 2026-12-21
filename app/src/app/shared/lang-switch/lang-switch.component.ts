import { Component, inject, ChangeDetectionStrategy } from '@angular/core';
import { I18nService, Lang } from '../../core/i18n/i18n.service';
import { TranslatePipe } from '../../core/i18n/translate.pipe';

/** Small Hindi / English switch. Each language is written in its own language so everyone can find it. */
@Component({
  selector: 'app-lang-switch',
  imports: [TranslatePipe],
  templateUrl: './lang-switch.component.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrl: './lang-switch.component.scss',
})
export class LangSwitchComponent {
  i18n = inject(I18nService);

  options: { code: Lang; label: string }[] = [
    { code: 'hi', label: 'हिंदी' },
    { code: 'en', label: 'English' },
  ];
}
