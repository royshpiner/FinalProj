import { Injectable, signal } from '@angular/core';

interface BoardMessage {
  readonly id: string;
  readonly text: string;
  readonly createdAt: string;
}

@Injectable()
export class MessageBoardState {
  private readonly entries = signal<readonly BoardMessage[]>([]);
  readonly messages = this.entries.asReadonly();
  private readonly visibility = signal(true);
  readonly visible = this.visibility.asReadonly();

  toggleVisibility(): void {
    this.visibility.update((visible) => !visible);
  }

  add(message: BoardMessage): void {
    this.entries.update((entries) =>
      entries.some((entry) => entry.id === message.id)
        ? entries
        : [message, ...entries],
    );
  }

  hide(): void {
    this.visibility.set(false);
  }
}