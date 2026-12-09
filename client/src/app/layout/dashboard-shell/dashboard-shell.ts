import {
  afterRenderEffect,
  Component,
  computed,
  DestroyRef,
  ElementRef,
  inject,
  signal,
  viewChild,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink, RouterLinkActive, RouterOutlet, Router } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthApi } from '../../features/auth/auth-api';
import { MessageBoardState } from '../message-board/message-board-state';
import { DashboardNotificationsConnection } from './dashboard-notifications-connection';
import { NotificationToasts } from '../notification-toasts/notification-toasts';
@Component({
  imports: [RouterLink, RouterLinkActive, RouterOutlet, NotificationToasts],
  selector: 'app-dashboard-shell',
  styleUrl: './dashboard-shell.scss',
  templateUrl: './dashboard-shell.html',
  providers: [MessageBoardState, DashboardNotificationsConnection],
})
export class DashboardShell {
  private readonly auth = inject(AuthApi);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly notificationsConnection = inject(DashboardNotificationsConnection);
  private readonly messageBoard = inject(MessageBoardState);
  protected readonly boardVisible = this.messageBoard.visible;
  private readonly boardToggle = viewChild<ElementRef<HTMLButtonElement>>('boardToggle');

  constructor() {
    afterRenderEffect({
      write: () => {
        if (!this.boardVisible()) {
          this.boardToggle()?.nativeElement.focus();
        }
      },
    });
    void this.notificationsConnection.start().catch((error: unknown) => {
      console.warn('Could not connect to live notifications.', error);
    });

    this.destroyRef.onDestroy(() => {
      void this.notificationsConnection.stop().catch((error: unknown) => {
        console.warn('Could not close the live notifications connection.', error);
      });
    });
  }

  protected toggleBoard(): void {
    this.messageBoard.toggleVisibility();
  }

  protected readonly currentUser = this.auth.currentUser;
  protected readonly signingOut = signal(false);
  protected readonly signOutError = signal('');
  protected readonly roleLabel = computed(() => this.currentUser()?.roles.join(', ') ?? '');

  protected readonly isAdmin = computed(() => this.currentUser()?.roles.includes('Admin') ?? false);

  protected signOut(): void {
    if (this.signingOut()) {
      return;
    }

    this.signOutError.set('');
    this.signingOut.set(true);
    this.auth
      .signOut()
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.signingOut.set(false)),
      )
      .subscribe({
        next: () => void this.router.navigateByUrl('/login', { replaceUrl: true }),
        error: () => this.signOutError.set('Could not sign out. Please try again.'),
      });
  }
}
