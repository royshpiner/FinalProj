import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, DestroyRef, inject, linkedSignal, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { finalize } from 'rxjs';
import { AuthApi } from '../../auth/auth-api';
import {
  CreateStationReleaseRequest,
  ReleaseDurationHours,
  StationReleasesApi,
} from '../station-releases-api';
import { Station } from '../station';
import { StationsLayout } from '../stations-layout/stations-layout';

@Component({
  imports: [StationsLayout],
  selector: 'app-blocked',
  styleUrl: './blocked.scss',
  templateUrl: './blocked.html',
})
export class Blocked {
  private readonly auth = inject(AuthApi);
  private readonly releaseApi = inject(StationReleasesApi);
  private readonly destroyRef = inject(DestroyRef);
  private pendingRelease: CreateStationReleaseRequest | null = null;

  protected readonly canRelease = computed(
    () => this.auth.currentUser()?.roles.includes('Admin') ?? false,
  );
  protected readonly releasing = signal(false);
  protected readonly releaseMessage = signal('');
  protected readonly releaseError = signal('');

  protected readonly stations = httpResource<Station[]>(() => '/api/stations');
  protected readonly searchTerm = signal('');

  protected readonly filteredStations = computed(() => {
    if (!this.stations.hasValue()) {
      return [];
    }

    const stations = this.stations.value();
    const query = this.searchTerm().trim().toLowerCase();

    if (!query) {
      return stations;
    }

    return stations.filter((station) =>
      [
        station.macAddress,
        station.ipAddress,
        station.switchName,
        station.switchPort,
        station.operatingSystem,
        station.blockType,
      ].some((value) => value.toLowerCase().includes(query)),
    );
  });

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
      checked: visibleIds.length > 0 && count === visibleIds.length,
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
    this.releaseMessage.set('');
    this.releaseError.set('');
    this.releasing.set(true);

    this.releaseApi.create(request).pipe(
      takeUntilDestroyed(this.destroyRef),
      finalize(() => this.releasing.set(false)),
    ).subscribe({
      next: (releases) => {
        this.pendingRelease = null;
        this.setStationsSelected(request.stationIds, false);
        this.releaseMessage.set(
          releases.length === 1
            ? '1 station temporarily released.'
            : `${releases.length} stations temporarily released.`,
        );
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

  protected refreshStations(): void {
    this.stations.reload();
  }
}
