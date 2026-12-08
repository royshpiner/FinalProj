import { DatePipe } from '@angular/common';
import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule } from '@angular/forms';
import { finalize } from 'rxjs';
import { MessageBoard } from '../../../layout/message-board/message-board';
import { MessageBoardState } from '../../../layout/message-board/message-board-state';
import {
  NotificationsApi,
  type NotificationItem,
  type NotificationSeverity,
} from './notifications-api';

@Component({
  imports: [DatePipe, MessageBoard, ReactiveFormsModule],
  selector: 'app-notifications',
  templateUrl: './notifications.html',
  styleUrl: './notifications.scss',
})
export class Notifications {
  private readonly api = inject(NotificationsApi);
  private readonly formBuilder = inject(NonNullableFormBuilder);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly form = this.formBuilder.group({
    title: '',
    body: '',
    severity: this.formBuilder.control<NotificationSeverity>('Info'),
  });

  protected readonly sending = signal(false);
  protected readonly sentTitle = signal('');
  protected readonly sendError = signal('');
  protected readonly boardVisible = inject(MessageBoardState).visible;
  protected readonly messages = signal<NotificationItem[] | null>(null);
  protected readonly loadingMessages = signal(false);
  protected readonly loadError = signal('');

  protected send(): void {
    if (this.sending()) {
      return;
    }

    this.sentTitle.set('');
    this.sendError.set('');

    const { title, body, severity } = this.form.getRawValue();
    const request = { title: title.trim(), body: body.trim(), severity };

    if (!request.title || !request.body) {
      this.sendError.set('Enter a title and message.');
      return;
    }

    this.sending.set(true);
    this.form.disable();

    this.api
      .create(request)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => {
          this.form.enable();
          this.sending.set(false);
        }),
      )
      .subscribe({
        next: (notification) => {
          this.form.reset();
          this.sentTitle.set(notification.title);
        },
        error: () => {
          this.sendError.set('Could not confirm that the notification was sent.');
        },
      });
  }

  protected showMessages(): void {
    if (this.loadingMessages()) {
      return;
    }

    this.loadError.set('');
    this.loadingMessages.set(true);

    this.api
      .list()
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.loadingMessages.set(false)),
      )
      .subscribe({
        next: (messages) => this.messages.set(messages),
        error: () => this.loadError.set('Could not load notifications. Try Show Messages again.'),
      });
  }
}
