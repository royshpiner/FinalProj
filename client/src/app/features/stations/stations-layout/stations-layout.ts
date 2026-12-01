import { Component, input, output } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';

@Component({
  imports: [RouterLink, RouterLinkActive],
  selector: 'app-stations-layout',
  styleUrl: './stations-layout.scss',
  templateUrl: './stations-layout.html',
})
export class StationsLayout {
  readonly refreshDisabled = input(false);
  readonly refreshRequested = output<void>();
}
