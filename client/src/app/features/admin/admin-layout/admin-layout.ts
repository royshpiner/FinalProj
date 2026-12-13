import { Component, inject } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { MessageBoard } from '../../../layout/message-board/message-board';
import { MessageBoardState } from '../../../layout/message-board/message-board-state';

@Component({
  imports: [RouterLink, RouterLinkActive, RouterOutlet, MessageBoard],
  selector: 'app-admin-layout',
  templateUrl: './admin-layout.html',
  styleUrl: './admin-layout.scss',
})
export class AdminLayout {
  protected readonly boardVisible = inject(MessageBoardState).visible;
}
