import { httpResource } from '@angular/common/http';
import { Injectable, signal } from '@angular/core';

interface BoardMessage {
  readonly id: string;
  readonly text: string;
  readonly createdAt: string;
  readonly kind: 'station' | 'user';
  readonly severity: 'success' | 'info' | 'warning';
}

@Injectable()
export class MessageBoardState {
  private readonly refreshVersion = signal(0);
  readonly activity = httpResource<readonly BoardMessage[]>(() => {
    this.refreshVersion();
    return { url: '/api/activity', timeout: 15_000 };
  });
  private readonly visibility = signal(true);
  readonly visible = this.visibility.asReadonly();

  toggleVisibility(): void {
    this.visibility.update((visible) => !visible);
  }

  refresh(): void {
    this.refreshVersion.update((version) => version + 1);
  }

  hide(): void {
    this.visibility.set(false);
  }
}
