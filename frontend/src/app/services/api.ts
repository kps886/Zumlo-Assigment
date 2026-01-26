import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

export interface SessionSummary {
  sessionId: string;
  segments: TranscriptSegment[];
  themes: string[];
  microActions: string[];
}

export interface TranscriptSegment {
  role: string;
  text: string;
  timestamp: string;
}

export interface DeviceSignal {
  type: string;
  value: number;
  unit: string;
  timestamp?: string;
}

export interface MoodSignal {
  mood: string;
  note: string;
  timestamp?: string;
}

export interface DailyInsight {
  date: string;
  summary: string;
  recommendedAction: string;
  deviceSignals: DeviceSignal[];
  moodSignals: MoodSignal[];
}

@Injectable({
  providedIn: 'root'
})
export class ApiService {
  private apiUrl = 'http://localhost:5043';

  constructor(private http: HttpClient) { }

  getSummary(sessionId: string): Observable<SessionSummary> {
    return this.http.get<SessionSummary>(`${this.apiUrl}/sessions/${sessionId}/summary`);
  }

  postDeviceSignal(signal: DeviceSignal): Observable<any> {
    return this.http.post(`${this.apiUrl}/signals/device`, signal);
  }

  postMoodSignal(signal: MoodSignal): Observable<any> {
    return this.http.post(`${this.apiUrl}/signals/mood`, signal);
  }

  getDailyInsight(date?: string): Observable<DailyInsight> {
    const query = date ? `?date=${date}` : '';
    return this.http.get<DailyInsight>(`${this.apiUrl}/insights/daily${query}`);
  }
}