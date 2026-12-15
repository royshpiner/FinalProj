import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, DestroyRef, inject, linkedSignal, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { finalize } from 'rxjs';
import { AuthApi } from '../../auth/auth-api';
import { StationColumnPicker } from '../station-column-picker/station-column-picker';
import { StationColumns } from '../station-columns';
import {
  CreateStationReleaseRequest,
  ReleaseDurationHours,
  StationReleasesApi,
} from '../station-releases-api';
import { filterStations, MacSortDirection, sortStationsByMac, Station } from '../station';
import { StationRowDetails } from '../station-row-details/station-row-details';
import { StationsLayout } from '../stations-layout/stations-layout';
import { MessageBoardState } from '../../../layout/message-board/message-board-state';

@Component({
  imports: [StationsLayout, StationColumnPicker, StationRowDetails],
  selector: 'app-blocked',
  styleUrl: './blocked.scss',
  templateUrl: './blocked.html',
})
export class Blocked {
  private readonly auth = inject(AuthApi);
  private readonly releaseApi = inject(StationReleasesApi);
  private readonly messageBoard = inject(MessageBoardState);
  private readonly destroyRef = inject(DestroyRef);
  private pendingRelease: CreateStationReleaseRequest | null = null;

  protected readonly columns = inject(StationColumns);

  protected readonly canRelease = computed(() => {
    const roles = this.auth.currentUser()?.roles ?? [];
    return roles.includes('Admin') || roles.includes('Operator');
  });
  protected readonly releasing = signal(false);
  protected readonly releaseError = signal('');

  protected readonly stations = httpResource<Station[]>(() => ({
    url: '/api/stations',
    timeout: 15_000,
  }));
  protected readonly expandedStationId = linkedSignal<Station[], string | null>({
    source: () => (this.stations.hasValue() ? this.stations.value() : []),
    computation: (stations, previous) => {
      const id = previous?.value ?? null;
      return stations.some((station) => station.id === id) ? id : null;
    },
  });
  protected readonly searchTerm = signal('');

  protected readonly filteredStations = computed(() =>
    this.stations.hasValue()
      ? filterStations(this.stations.value(), this.searchTerm())
      : [],
  );

  protected readonly macSortDirection = signal<MacSortDirection>('ascending');
  protected readonly sortedStations = computed(() =>
    sortStationsByMac(this.filteredStations(), this.macSortDirection()),
  );

  protected readonly selectedStationIds = linkedSignal<Station[], ReadonlySet<string>>({
    source: () => this.stations.hasValue() ? this.stations.value() : [],
    computation: (stations, previous) =>
      new Set(
        stations
          .filter((station) => previous?.value.has(station.id))
          .map((station) => station.id),
      ),
  });

  protected readonly releaseDisabled = computed(() =>
    this.releasing() ||
    this.stations.isLoading() ||
    this.selectedStationIds().size === 0,
  );

  protected readonly visibleStationIds = computed(() =>
    this.filteredStations().map((station) => station.id),
  );

  protected readonly visibleSelection = computed(() => {
    const visibleIds = this.visibleStationIds();
    const selectedIds = this.selectedStationIds();
    const count = visibleIds.filter((id) => selectedIds.has(id)).length;

    return {
      // The minus is drawn by indeterminate. A checked input toggles off when clicked.
      checked: count > 0,
      indeterminate: count > 0 && count < visibleIds.length,
    };
  });

  protected setStationsSelected(stationIds: readonly string[], checked: boolean): void {
    this.selectedStationIds.update((current) => {
      const next = new Set(current);

      for (const stationId of stationIds) {
        if (checked) {
          next.add(stationId);
        } else {
          next.delete(stationId);
        }
      }

      return next;
    });
  }

  protected releaseStations(durationHours: ReleaseDurationHours): void {
    if (!this.canRelease() || this.releaseDisabled()) {
      return;
    }

    const stationIds = [...this.selectedStationIds()].sort();
    const pending = this.pendingRelease;
    const request = pending &&
      pending.durationHours === durationHours &&
      pending.stationIds.length === stationIds.length &&
      pending.stationIds.every((id, index) => id === stationIds[index])
      ? pending
      : { requestId: crypto.randomUUID(), stationIds, durationHours };

    this.pendingRelease = request;
    this.releaseError.set('');
    this.releasing.set(true);

    this.releaseApi.create(request).pipe(
      takeUntilDestroyed(this.destroyRef),
      finalize(() => this.releasing.set(false)),
    ).subscribe({
      next: () => {
        this.pendingRelease = null;
        this.setStationsSelected(request.stationIds, false);
        this.messageBoard.refresh();
        this.stations.reload();
      },
      error: (error: unknown) => {
        const conflict = error instanceof HttpErrorResponse && error.status === 409;

        this.releaseError.set(conflict
          ? 'A selected station could not be released. Refresh and review the selection.'
          : 'Could not confirm the release. Retry with the same selection and duration.');
      },
    });
  }

  protected toggleMacSort(): void {
    this.macSortDirection.update((direction) =>
      direction === 'ascending' ? 'descending' : 'ascending',
    );
  }

  protected refreshStations(): void {
    this.stations.reload();
  }
}
