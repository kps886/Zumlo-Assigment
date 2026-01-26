import { Routes } from '@angular/router';
import { ChatComponent } from './components/chat/chat';
import { InsightsComponent } from './components/insights/insights';

export const routes: Routes = [
    { path: '', component: ChatComponent },
    { path: 'insights', component: InsightsComponent }
];
