import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';

export type ReleaseDurationHours = 1 | 10;

export interface CreateStationReleaseRequest {
  readonly requestId: string;
  readonly stationIds: readonly string[];
  readonly durationHours: ReleaseDurationHours;
}

interface SavedStationRelease {
  readonly stationId: string;
  readonly releasedAt: string;
  readonly expiresAt: string;
}

@Injectable({ providedIn: 'root' })
export class StationReleasesApi {
  private readonly http = inject(HttpClient);

  create(request: CreateStationReleaseRequest) {
    return this.http.post<SavedStationRelease[]>('/api/station-releases', request, {
      timeout: 15_000,
    });
  }
}
