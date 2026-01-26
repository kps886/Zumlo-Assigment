import { ChangeDetectorRef, Component, OnDestroy, OnInit } from '@angular/core';
import { Subscription } from 'rxjs';
import { WebSocketService, WebSocketMessage } from '../../services/web-socket';
import { ApiService, SessionSummary } from '../../services/api';
import { DatePipe, NgClass } from '@angular/common';

interface ChatMessage {
  role: 'user' | 'assistant';
  text: string;
  isFinal?: boolean;
}

@Component({
  selector: 'app-chat',
  imports: [DatePipe, NgClass],
  templateUrl: './chat.html',
  styleUrl: './chat.scss',
})
export class ChatComponent implements OnInit, OnDestroy {
  messages: ChatMessage[] = [];
  isRecording = false;
  status = 'Idle';
  
  private mediaRecorder: MediaRecorder | null = null;
  private socketSub: Subscription | null = null;
  private chunkIndex = 0;
  summary: SessionSummary | null = null;
  sessionId: string | null = null;

  constructor(
    private wsService: WebSocketService,
    private apiService: ApiService,
    private cdr: ChangeDetectorRef
  ) {}

  ngOnInit() {
    this.wsService.connect();
    this.socketSub = this.wsService.message$.subscribe((msg: WebSocketMessage) => {
      this.handleServerMessage(msg);
    });
  }

  ngOnDestroy() {
    this.socketSub?.unsubscribe();
    this.wsService.disconnect();
  }

  async toggleRecording() {
    if (this.isRecording) {
      this.stopRecording();
    } else {
      await this.startRecording();
    }
  }

  async startRecording() {
    try {
      const stream = await navigator.mediaDevices.getUserMedia({ audio: true });
      
      this.mediaRecorder = new MediaRecorder(stream);
      this.chunkIndex = 0;
      this.isRecording = true;
      this.status = 'Listening...';
      this.cdr.detectChanges();
      
      this.messages.push({ role: 'user', text: '🎤 (Audio Message)' });
      this.mediaRecorder.start(250);

      this.mediaRecorder.ondataavailable = async (event) => {
        if (event.data.size > 0) {
          await this.sendAudioChunk(event.data);
        }
      };

    } catch (err) {
      console.error('Microphone access denied:', err);
      this.status = 'Error: Mic denied';
    }
  }

  endSession() {
    this.wsService.sendMessage('session.end', {});
    this.status = 'Ending Session...';
  }

  stopRecording() {
    if (this.mediaRecorder && this.isRecording) {
      this.mediaRecorder.stop();
      this.isRecording = false;
      this.status = 'Processing...';

      this.wsService.sendMessage('audio.end', {});
      
      this.mediaRecorder.stream.getTracks().forEach(track => track.stop());
    }
  }

  private async sendAudioChunk(blob: Blob) {
    const reader = new FileReader();
    reader.readAsDataURL(blob);
    reader.onloadend = () => {
      const base64Data = (reader.result as string).split(',')[1];
      
      this.wsService.sendMessage('audio.chunk', {
        chunkIndex: this.chunkIndex++,
        data: base64Data
      });
    };
  }

  private handleServerMessage(msg: WebSocketMessage) {
    if (msg.type === 'transcript.partial') {
        const text = msg.payload.text || '';
        const lastMsg = this.messages[this.messages.length - 1];
        if (lastMsg && lastMsg.role === 'user') {
            lastMsg.text += text;
            this.cdr.detectChanges();
        }
    }
    else if (msg.type === 'assistant.delta') {
      this.status = 'Responding...';
      const text = msg.payload.text || '';
      
      const lastMsg = this.messages[this.messages.length - 1];
      if (lastMsg && lastMsg.role === 'assistant') {
        lastMsg.text += text;
      } else {
        this.messages.push({ role: 'assistant', text: text });
      }
      
      this.cdr.detectChanges();
    }
    else if (msg.type === 'assistant.complete') {
        this.status = 'Idle';
        this.cdr.detectChanges();
    }
    else if (msg.type === 'session.end') {
        this.status = 'Session Ended';
        const payload = msg.payload as any;
        if (payload && payload.sessionId) {
            this.apiService.getSummary(payload.sessionId).subscribe(data => {
                this.summary = data;
                this.apiService.postChatSignal(data).subscribe({
                    next: () => console.log('Insight signal sent'),
                    error: (err) => console.error('Failed to send insight signal', err)
                });
                this.cdr.detectChanges();
            });
        }
    }
  }
  getStatusClass() {
    switch (this.status) {
      case 'Listening...': return 'listening';
      case 'Processing...': return 'processing';
      case 'Responding...': return 'responding';
      case 'Session Ended': return 'ended';
      default: return 'idle';
    }
  }
}
