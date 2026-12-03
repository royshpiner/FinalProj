import { DatePipe } from '@angular/common';
import { Component, inject, input } from '@angular/core';
import { StationColumns } from '../station-columns';
import { Station } from '../station';

@Component({
  imports: [DatePipe],
  selector: 'app-station-row-details',
  templateUrl: './station-row-details.html',
  styleUrl: './station-row-details.scss',
})
export class StationRowDetails {
  readonly station = input.required<Station>();
  readonly releaseExpiresAt = input<string>();
  protected readonly fields = inject(StationColumns).options;
}
