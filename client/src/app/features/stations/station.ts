export interface Station {
  readonly id: string;
  readonly macAddress: string;
  readonly ipAddress: string;
  readonly switchName: string;
  readonly switchPort: string;
  readonly operatingSystem: string;
  readonly blockType: string;
}

export function filterStations<T extends Station>(
    stations: readonly T[],
    searchTerm: string,
  ): readonly T[] {
    const query = searchTerm.trim().toLowerCase();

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
  }

export type MacSortDirection = 'ascending' | 'descending';

export function sortStationsByMac<T extends Station>(
  stations: readonly T[],
  direction: MacSortDirection,
): readonly T[] {
  const order = direction === 'ascending' ? 1 : -1;

  return [...stations].sort((left, right) =>
    order * left.macAddress.toLowerCase().localeCompare(right.macAddress.toLowerCase()),
  );
}
