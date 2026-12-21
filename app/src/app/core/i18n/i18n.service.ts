import { Injectable, effect, signal } from '@angular/core';
import { OrderStatus, OrderType, PackUnit, PaymentMethod } from '../models';
import { EN, TranslationKey, Translations } from './en';
import { HI } from './hi';

export type Lang = 'hi' | 'en';
export type TranslateParams = Record<string, string | number>;

const STORAGE_KEY = 'gb_lang';
const DICTIONARIES: Record<Lang, Translations> = { en: EN, hi: HI };

/** Error body the API sends: { code, error, args }. See api/GaonBazaar.Api/Services/ApiError.cs */
interface ApiErrorBody {
  code?: string;
  error?: string;
  args?: TranslateParams;
}

/**
 * Holds the chosen language (Hindi or English) and turns translation keys into text.
 * Templates use the `t` pipe; code uses `i18n.t(...)`.
 */
@Injectable({ providedIn: 'root' })
export class I18nService {
  /** Current language. Reading it inside a template or computed() keeps the screen up to date. */
  readonly lang = signal<Lang>(this.initialLang());

  /** True once the user has picked a language. Until then the first-launch language screen is shown. */
  readonly chosen = signal(this.readSaved() !== null);

  constructor() {
    // Keep <html lang="..."> correct for screen readers and fonts.
    effect(() => {
      document.documentElement.lang = this.lang();
    });
  }

  setLang(lang: Lang) {
    this.lang.set(lang);
    this.chosen.set(true);
    try {
      localStorage.setItem(STORAGE_KEY, lang);
    } catch {
      /* storage may be unavailable, the choice then lasts until the app closes */
    }
  }

  /** Translates a key and fills in {placeholders}. */
  t(key: TranslationKey, params: TranslateParams = {}): string {
    return DICTIONARIES[this.lang()][key].replace(/\{(\w+)\}/g, (_, name: string) => String(params[name] ?? ''));
  }

  status(status: OrderStatus): string {
    return this.t(`status.${status}`);
  }

  orderType(type: OrderType): string {
    return this.t(`orderType.${type}`);
  }

  /** "250 g", "1 kg", "500 ml" or "1 L" (or in Hindi) for a pack size in grams or ml. */
  packLabel(size: number, unit: PackUnit = 'Weight'): string {
    const n = size < 1000 ? size : size / 1000;
    if (unit === 'Volume') return this.t(size < 1000 ? 'pack.ml' : 'pack.l', { n });
    return this.t(size < 1000 ? 'pack.g' : 'pack.kg', { n });
  }

  payment(method: PaymentMethod): string {
    return this.t(`payment.${method}`);
  }

  /** Turns any error from an API call into a short message in the chosen language. */
  errorMessage(error: unknown): string {
    const http = error as { status?: number; error?: ApiErrorBody };
    const code = http?.error?.code;
    if (code) {
      const key = `error.${code}`;
      if (key in EN) return this.t(key as TranslationKey, http.error?.args);
    }
    if (http?.status === 0) return this.t('error.NETWORK');
    if (http?.status === 401) return this.t('error.UNAUTHORIZED');
    return this.t('error.UNKNOWN');
  }

  /** The language saved on the phone, or null if the user has not chosen yet. */
  private readSaved(): Lang | null {
    try {
      const saved = localStorage.getItem(STORAGE_KEY);
      if (saved === 'hi' || saved === 'en') return saved;
    } catch {
      /* ignore */
    }
    return null;
  }

  /** Saved choice, otherwise Hindi (the app is made for villages). */
  private initialLang(): Lang {
    return this.readSaved() ?? 'hi';
  }
}
