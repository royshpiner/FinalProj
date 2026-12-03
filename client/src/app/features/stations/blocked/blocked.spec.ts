import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { MessageBoardState } from '../../../layout/message-board/message-board-state';
import { Station } from '../station';
import { Blocked } from './blocked';

describe('Blocked station selection', () => {
  const stations: Station[] = [10, 11, 20].map((address) => ({
    id: `station-${address}`,
    macAddress: `02:00:00:00:00:${address}`,
    ipAddress: `192.0.2.${address}`,
    switchName: address === 20 ? 'Switch B' : 'Switch A',
    switchPort: `Gi1/0/${address}`,
    operatingSystem: 'Ubuntu',
    blockType: 'Policy',
  }));

  let fixture: ComponentFixture<Blocked>;
  let page: HTMLElement;
  let http: HttpTestingController;

  beforeEach(async () => {
    TestBed.configureTestingModule({
      imports: [Blocked],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        MessageBoardState,
      ],
    });

    fixture = TestBed.createComponent(Blocked);
    page = fixture.nativeElement;
    http = TestBed.inject(HttpTestingController);
    TestBed.tick();
    http.expectOne({ method: 'GET', url: '/api/stations' }).flush(stations);
    http.expectOne({ method: 'GET', url: '/api/activity' }).flush([]);
    await fixture.whenStable();
  });

  afterEach(() => http.verify());

  function headerCheckbox(): HTMLInputElement {
    return page.querySelector<HTMLInputElement>('thead input[type="checkbox"]')!;
  }

  function rowCheckboxes(): HTMLInputElement[] {
    return Array.from(page.querySelectorAll<HTMLInputElement>('tbody input[type="checkbox"]'));
  }

  async function click(checkbox: HTMLInputElement): Promise<void> {
    checkbox.click();
    await fixture.whenStable();
  }

  it('selects all from empty and clears from either all or partial selection', async () => {
    await click(headerCheckbox());
    expect(rowCheckboxes().map((checkbox) => checkbox.checked)).toEqual([true, true, true]);

    await click(headerCheckbox());
    expect(rowCheckboxes().map((checkbox) => checkbox.checked)).toEqual([false, false, false]);

    await click(rowCheckboxes()[0]);
    expect(headerCheckbox().indeterminate).toBe(true);

    await click(headerCheckbox());
    expect(headerCheckbox().indeterminate).toBe(false);
    expect(headerCheckbox().checked).toBe(false);
    expect(rowCheckboxes().map((checkbox) => checkbox.checked)).toEqual([false, false, false]);
  });

  it('clears only visible selections when a search is active', async () => {
    await click(rowCheckboxes()[0]);
    await click(rowCheckboxes()[2]);

    const search = page.querySelector<HTMLInputElement>('input[type="search"]')!;
    search.value = 'Switch A';
    search.dispatchEvent(new Event('input', { bubbles: true }));
    await fixture.whenStable();

    expect(rowCheckboxes()).toHaveLength(2);
    expect(headerCheckbox().indeterminate).toBe(true);
    await click(headerCheckbox());
    expect(rowCheckboxes().map((checkbox) => checkbox.checked)).toEqual([false, false]);

    search.value = '';
    search.dispatchEvent(new Event('input', { bubbles: true }));
    await fixture.whenStable();

    expect(rowCheckboxes().map((checkbox) => checkbox.checked)).toEqual([false, false, true]);
  });
});
