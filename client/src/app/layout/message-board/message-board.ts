import { DatePipe } from '@angular/common';
import { Component, inject } from '@angular/core';
import { MessageBoardState } from './message-board-state';

@Component({
  imports: [DatePipe],
  selector: 'app-message-board',
  styleUrl: './message-board.scss',
  templateUrl: './message-board.html',
})
export class MessageBoard {
  private readonly state = inject(MessageBoardState);
  protected readonly activity = this.state.activity;

  protected retry(): void {
    this.state.refresh();
  }

  protected close(): void {
    this.state.hide();
  }
}
