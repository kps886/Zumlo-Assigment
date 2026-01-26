import { ChangeDetectorRef, Component, OnInit } from '@angular/core';

import { ApiService, DailyInsight } from '../../services/api';

@Component({
  selector: 'app-insights',
  standalone: true,
  imports: [], 
  templateUrl: './insights.html',
  styleUrls: ['./insights.scss']
})
export class InsightsComponent implements OnInit {
  insight: DailyInsight | null = null;
  isLoading = false;

  constructor(private apiService: ApiService,
    private cdr: ChangeDetectorRef
  ) {}

  ngOnInit() {
    this.refreshInsight();
  }

  refreshInsight() {
    this.isLoading = true;
    this.apiService.getDailyInsight().subscribe({
      next: (data) => {
        this.insight = data;
        this.cdr.detectChanges();
        this.isLoading = false;
      },
      error: (err) => {
        console.error(err);
        this.isLoading = false;
      }
    });
  }

  addSleep(hours: number) {
    this.apiService.postDeviceSignal({
      type: 'Sleep',
      value: hours,
      unit: 'Hours'
    }).subscribe(() => this.refreshInsight());
  }

  addMood(mood: string) {
    this.apiService.postMoodSignal({
      mood: mood,
      note: 'Added via Dashboard'
    }).subscribe(() => this.refreshInsight());
  }
}