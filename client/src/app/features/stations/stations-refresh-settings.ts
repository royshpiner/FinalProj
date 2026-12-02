import { Injectable, signal } from '@angular/core';

type RefreshMode = 'automatic' | 'manual';

@Injectable({ providedIn: 'root' })
export class StationsRefreshSettings {
  private readonly selectedMode = signal<RefreshMode>('automatic');
  readonly mode = this.selectedMode.asReadonly();

  setMode(mode: string): void {
    if (mode === 'automatic' || mode === 'manual') {
      this.selectedMode.set(mode);
    }
  }
}