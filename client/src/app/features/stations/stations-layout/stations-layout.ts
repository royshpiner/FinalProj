import { Component, inject, input, output } from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { EMPTY, interval, switchMap } from 'rxjs';
import { MessageBoard } from '../../../layout/message-board/message-board';
import { MessageBoardState } from '../../../layout/message-board/message-board-state';
import { StationsRefreshSettings } from '../stations-refresh-settings';

@Component({
  imports: [RouterLink, RouterLinkActive, MessageBoard],
  selector: 'app-stations-layout',
  styleUrl: './stations-layout.scss',
  templateUrl: './stations-layout.html',
})
export class StationsLayout {
  readonly refreshDisabled = input(false);
  readonly refreshRequested = output<void>();

  protected readonly boardVisible = inject(MessageBoardState).visible;
  protected readonly refreshSettings = inject(StationsRefreshSettings);

  constructor() {
    toObservable(this.refreshSettings.mode)
      .pipe(
        switchMap((mode) => (mode === 'automatic' ? interval(10_000) : EMPTY)),
        takeUntilDestroyed(),
      )
      .subscribe(() => this.requestRefresh());
  }

  protected requestRefresh(): void {
    if (!this.refreshDisabled()) {
      this.refreshRequested.emit();
    }
  }
}