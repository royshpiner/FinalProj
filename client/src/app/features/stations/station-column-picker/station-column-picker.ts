import { Component, inject } from '@angular/core';
import { StationColumns } from '../station-columns';

@Component({
  selector: 'app-station-column-picker',
  templateUrl: './station-column-picker.html',
  styleUrl: './station-column-picker.scss',
})
export class StationColumnPicker {
  protected readonly columns = inject(StationColumns);
}
