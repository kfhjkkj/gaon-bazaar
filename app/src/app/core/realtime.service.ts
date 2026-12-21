import { Injectable, inject } from '@angular/core';
import * as signalR from '@microsoft/signalr';
import { environment } from '../../environments/environment';
import { AuthService } from './auth.service';

/** Live updates from the server (new orders, status changes, and rider locations). */
@Injectable({ providedIn: 'root' })
export class RealtimeService {
  private auth = inject(AuthService);
  private conn: signalR.HubConnection | null = null;

  async connect(): Promise<signalR.HubConnection> {
    if (this.conn && this.conn.state === signalR.HubConnectionState.Connected) return this.conn;
    if (!this.conn) {
      this.conn = new signalR.HubConnectionBuilder()
        .withUrl(`${environment.apiBase}/hubs/orders`, { accessTokenFactory: () => this.auth.token() ?? '' })
        .withAutomaticReconnect()
        .build();
    }
    if (this.conn.state === signalR.HubConnectionState.Disconnected) await this.conn.start();
    return this.conn;
  }

  async joinOrder(orderId: number) {
    const c = await this.connect();
    await c.invoke('JoinOrder', orderId);
  }

  async joinShop(shopId: number) {
    const c = await this.connect();
    await c.invoke('JoinShop', shopId);
  }

  async on<T>(event: string, handler: (payload: T) => void) {
    const c = await this.connect();
    c.off(event);
    c.on(event, handler);
  }

  async disconnect() {
    if (this.conn) {
      await this.conn.stop();
      this.conn = null;
    }
  }
}
