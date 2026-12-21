import { Injectable, computed, inject, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';
import { environment } from '../../environments/environment';
import { Me, Role } from './models';

interface Session {
  token: string;
  user: Me;
}

const KEY = 'gb_session';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private http = inject(HttpClient);
  private api = `${environment.apiBase}/api`;

  private session = signal<Session | null>(this.load());
  readonly user = computed(() => this.session()?.user ?? null);
  readonly token = computed(() => this.session()?.token ?? null);
  readonly loggedIn = computed(() => this.session() !== null);

  sendOtp(phone: string) {
    return firstValueFrom(this.http.post<{ sent: boolean }>(`${this.api}/auth/send-otp`, { phone }));
  }

  async verifyOtp(phone: string, code: string, name?: string, role?: Role): Promise<Me> {
    const res = await firstValueFrom(
      this.http.post<Session>(`${this.api}/auth/verify-otp`, { phone, code, name: name || null, role: role || null }),
    );
    this.session.set(res);
    this.save(res);
    return res.user;
  }

  logout() {
    this.session.set(null);
    try {
      localStorage.removeItem(KEY);
    } catch {
      /* storage may be unavailable */
    }
  }

  private load(): Session | null {
    try {
      const raw = localStorage.getItem(KEY);
      return raw ? (JSON.parse(raw) as Session) : null;
    } catch {
      return null;
    }
  }

  private save(s: Session) {
    try {
      localStorage.setItem(KEY, JSON.stringify(s));
    } catch {
      /* storage may be unavailable */
    }
  }
}
