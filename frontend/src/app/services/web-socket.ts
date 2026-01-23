import { Injectable } from '@angular/core';
import { Subject } from 'rxjs';

export interface WebSocketMessage {
  type: string;
  payload: any;
}

@Injectable({
  providedIn: 'root'
})
export class WebSocketService {
  private socket: WebSocket | null = null;
  private readonly URL = 'ws://localhost:5043/ws';
  public message$ = new Subject<WebSocketMessage>();
  public connected$ = new Subject<boolean>();

  constructor() { }

  connect() {
    this.socket = new WebSocket(this.URL);

    this.socket.onopen = () => {
      console.log('Connected to WebSocket');
      this.connected$.next(true);
      this.sendMessage('session.start', { userId: 'demo-user' });
    };

    this.socket.onmessage = (event) => {
      try {
        const message: WebSocketMessage = JSON.parse(event.data);
        this.message$.next(message);
      } catch (err) {
        console.error('Error parsing message', err);
      }
    };

    this.socket.onclose = () => {
      console.log('Disconnected');
      this.connected$.next(false);
    };

    this.socket.onerror = (error) => {
      console.error('WebSocket error:', error);
    };
  }

  sendMessage(type: string, payload: any = {}) {
    if (this.socket && this.socket.readyState === WebSocket.OPEN) {
      const message = JSON.stringify({ type, payload });
      this.socket.send(message);
    } else {
      console.warn('Socket not open. Cannot send:', type);
    }
  }

  disconnect() {
    if (this.socket) {
      this.socket.close();
      this.socket = null;
    }
  }
}