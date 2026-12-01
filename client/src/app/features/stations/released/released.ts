import { DatePipe } from '@angular/common';
import { httpResource } from '@angular/common/http';
import { Component, computed } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { interval, map } from 'rxjs';
import { Station } from '../station';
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
  protected readonly stations = httpResource<ReleasedStation[]>(
    () => '/api/stations?status=released',
  );
  private readonly now = toSignal(interval(1_000).pipe(map(() => Date.now())), {
    initialValue: Date.now(),
  });

  protected readonly releasedRows = computed(() => {
    if (!this.stations.hasValue()) {
      return [];
    }

    const now = this.now();
    return this.stations.value().map((station) => {
      const secondsRemaining = Math.max(0, Math.ceil((Date.parse(station.releaseExpiresAt) - now) / 1_000));

      return {
        station,
        secondsRemaining,
        countdown: this.formatCountdown(secondsRemaining),
      };
    });
  });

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
