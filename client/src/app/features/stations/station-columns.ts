import { computed, Injectable, signal } from '@angular/core';

const optionalColumns = [
  { key: 'ipAddress', label: 'IP address' },
  { key: 'switchName', label: 'Switch' },
  { key: 'switchPort', label: 'Port' },
  { key: 'operatingSystem', label: 'Operating system' },
  { key: 'blockType', label: 'Block type' },
] as const;

type OptionalColumnKey = (typeof optionalColumns)[number]['key'];

@Injectable({ providedIn: 'root' })
export class StationColumns {
  private readonly hidden = signal<ReadonlySet<OptionalColumnKey>>(new Set());
  readonly options = optionalColumns;
  readonly visible = computed(() =>
    this.options.filter((column) => !this.hidden().has(column.key)),
  );

  setVisible(key: OptionalColumnKey, visible: boolean): void {
    this.hidden.update((current) => {
      const next = new Set(current);
      if (visible) {
        next.delete(key);
      } else {
        next.add(key);
      }
      return next;
    });
  }
}
