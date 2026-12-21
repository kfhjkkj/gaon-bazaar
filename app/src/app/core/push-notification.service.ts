import { Injectable, inject, signal } from '@angular/core';
import { Capacitor } from '@capacitor/core';
import { PushNotifications, Token } from '@capacitor/push-notifications';
import { Router } from '@angular/router';
import { ApiService } from './api.service';

@Injectable({ providedIn: 'root' })
export class PushNotificationService {
  private api = inject(ApiService);
  private router = inject(Router);
  private initialized = false;
  private oscillator: OscillatorNode | null = null;
  private gain: GainNode | null = null;
  private audio: AudioContext | null = null;
  private ringTimer = 0;
  readonly error = signal('');

  async register() {
    if (!Capacitor.isNativePlatform() || this.initialized) return;
    this.error.set('');
    const permission = await PushNotifications.checkPermissions();
    const result = permission.receive === 'granted' ? permission : await PushNotifications.requestPermissions();
    if (result.receive !== 'granted') return;

    await PushNotifications.addListener('registration', (token: Token) => void this.saveToken(token));
    await PushNotifications.addListener('registrationError', (event) => {
      this.error.set(String(event.error || 'Push registration failed'));
    });
    await PushNotifications.addListener('pushNotificationReceived', () => this.ringLocally());
    await PushNotifications.addListener('pushNotificationActionPerformed', (event) => {
      const type = event.notification.data?.type;
      void this.router.navigateByUrl(type === 'new_order' ? '/owner' : '/rider');
      this.stopRinging();
    });
    await PushNotifications.register();
    this.initialized = true;
  }

  ringLocally() {
    this.stopRinging();
    try {
      this.audio = new AudioContext();
      this.oscillator = this.audio.createOscillator();
      this.gain = this.audio.createGain();
      this.oscillator.frequency.value = 950;
      this.gain.gain.value = 0;
      this.oscillator.connect(this.gain);
      this.gain.connect(this.audio.destination);
      this.oscillator.start();
      let audible = false;
      this.ringTimer = window.setInterval(() => {
        audible = !audible;
        if (this.gain && this.audio) this.gain.gain.setTargetAtTime(audible ? 0.22 : 0, this.audio.currentTime, 0.02);
        if (audible) navigator.vibrate?.([350, 150, 350]);
      }, 450);
    } catch (error) {
      this.error.set(error instanceof Error ? error.message : 'Could not play the alert sound');
    }
  }

  stopRinging() {
    if (this.ringTimer) window.clearInterval(this.ringTimer);
    this.ringTimer = 0;
    this.oscillator?.stop();
    this.oscillator?.disconnect();
    this.gain?.disconnect();
    this.oscillator = null;
    this.gain = null;
    if (this.audio && this.audio.state !== 'closed') void this.audio.close();
    this.audio = null;
    navigator.vibrate?.(0);
  }

  private async saveToken(token: Token) {
    try {
      await this.api.registerPushToken(token.value);
    } catch (error) {
      this.error.set(error instanceof Error ? error.message : 'Could not register push token');
    }
  }
}
