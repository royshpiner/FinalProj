import { DatePipe } from '@angular/common';
import { httpResource } from '@angular/common/http';
import { Component, computed, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { interval, map } from 'rxjs';
import { filterStations, MacSortDirection, sortStationsByMac, Station } from '../station';
import { StationsLayout } from '../stations-layout/stations-layout';

interface ReleasedStation extends Station {
  readonly releaseExpiresAt: string;
}

@Component({
  imports: [DatePipe, StationsLayout],
  selector: 'app-released',
  styleUrl: './released.scss',
  templateUrl: './released.html',
})
export class Released {
  protected readonly stations = httpResource<ReleasedStation[]>(() => ({
    url: '/api/stations',
    params: { status: 'released' },
    timeout: 15_000,
  }));
  private readonly now = toSignal(interval(1_000).pipe(map(() => Date.now())), {
    initialValue: Date.now(),
  });
  protected readonly searchTerm = signal('');

  private readonly filteredStations = computed(() =>
    this.stations.hasValue()
      ? filterStations(this.stations.value(), this.searchTerm())
      : [],
  );

  protected readonly macSortDirection = signal<MacSortDirection>('ascending');
  private readonly sortedStations = computed(() =>
    sortStationsByMac(this.filteredStations(), this.macSortDirection()),
  );

  protected readonly releasedRows = computed(() => {
    const now = this.now();
    return this.sortedStations().map((station) => {
      const secondsRemaining = Math.max(
        0,
        Math.ceil((Date.parse(station.releaseExpiresAt) - now) / 1_000),
      );

      return {
        station,
        secondsRemaining,
        countdown: this.formatCountdown(secondsRemaining),
      };
    });
  });

  protected toggleMacSort(): void {
    this.macSortDirection.update((direction) =>
      direction === 'ascending' ? 'descending' : 'ascending',
    );
  }

  protected refreshStations(): void {
    this.stations.reload();
  }

  private formatCountdown(totalSeconds: number): string {
    const hours = Math.floor(totalSeconds / 3_600);
    const minutes = Math.floor((totalSeconds % 3_600) / 60);
    const seconds = totalSeconds % 60;

    return [hours, minutes, seconds].map((part) => String(part).padStart(2, '0')).join(':');
  }
}
