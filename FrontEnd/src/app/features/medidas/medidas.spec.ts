import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { EvolucaoCorporal } from './evolucao-corporal';
import { Medidas } from './medidas';
import { BodyMeasurement } from './medidas-data.service';

const empty = { weightKg: null, neckCm: null, chestCm: null, abdomenCm: null, hipsCm: null, thighCm: null, bicepsCm: null, calfCm: null, composition: null };
const records: BodyMeasurement[] = [
  { ...empty, id: 1, measuredOn: '2026-01-10', weightKg: 82, neckCm: 39 },
  { ...empty, id: 3, measuredOn: '2026-03-10', weightKg: 79.5 },
  { ...empty, id: 2, measuredOn: '2026-02-10', weightKg: 81, neckCm: 39.5 },
];

describe('Peso e medidas', () => {
  const user = signal<{ id: string; name: string; email: string } | null>(null);
  let http: HttpTestingController;

  beforeEach(() => {
    user.set({ id: 'a', name: 'A', email: 'a@example.com' });
    TestBed.configureTestingModule({ providers: [
      provideRouter([]), provideHttpClient(), provideHttpClientTesting(), { provide: AuthService, useValue: { user } },
    ] });
    http = TestBed.inject(HttpTestingController);
  });
  afterEach(() => http.verify({ ignoreCancelled: true }));

  function open<T>(component: new () => T, response = records): { fixture: ComponentFixture<T>; page: HTMLElement } {
    const fixture = TestBed.createComponent(component);
    fixture.detectChanges();
    http.expectOne('/api/body-measurements').flush(response);
    fixture.detectChanges();
    return { fixture, page: fixture.nativeElement };
  }
  function fill(page: HTMLElement, name: string, value: string): void {
    const input = [...page.querySelectorAll<HTMLInputElement>('form input')].find(item => item.closest('label')!.textContent!.trim().startsWith(name))!;
    input.value = value;
    input.dispatchEvent(new Event('input'));
  }
  const submit = (page: HTMLElement) => page.querySelector('form')!.dispatchEvent(new Event('submit'));
  const button = (page: Element, text: string) => [...page.querySelectorAll('button')].find(item => item.textContent!.includes(text))!;

  it('lista o histórico do mais recente ao mais antigo, só com o que foi informado', () => {
    const { page } = open(Medidas);
    const entries = [...page.querySelectorAll('article')];
    expect(entries.map(item => item.querySelector('time')!.textContent)).toEqual(['10/03/2026', '10/02/2026', '10/01/2026']);
    expect(entries[0].textContent).toContain('79,5 kg');
    expect(entries[0].textContent).not.toContain('Pescoço');
  });

  it('exige ao menos uma medida e rejeita data futura ou valor inválido', () => {
    const { fixture, page } = open(Medidas, []);
    submit(page);
    fixture.detectChanges();
    expect(page.textContent).toContain('Informe ao menos uma medida.');
    fill(page, 'Peso', '0');
    submit(page);
    fixture.detectChanges();
    expect(page.textContent).toContain('Use um valor de 0,01 a 999,99');
    fill(page, 'Peso', '80');
    fill(page, 'Data', '2999-01-01');
    submit(page);
    fixture.detectChanges();
    expect(page.textContent).toContain('que não esteja no futuro');
    http.expectNone(request => request.method === 'POST');
  });

  it('registra as medidas e atualiza o histórico', () => {
    const { fixture, page } = open(Medidas, []);
    fill(page, 'Data', '2026-04-10');
    fill(page, 'Peso', '78.25');
    fill(page, 'Panturrilha', '38');
    submit(page);
    const request = http.expectOne('/api/body-measurements');
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({ ...empty, measuredOn: '2026-04-10', weightKg: 78.25, calfCm: 38 });
    request.flush({ ...request.request.body, id: 9 });
    fixture.detectChanges();
    expect(page.textContent).toContain('Medidas registradas.');
    expect(page.querySelector('article')!.textContent).toContain('78,25 kg');
  });

  it('edita abaixo do registro e mantém os valores quando a data já existe', () => {
    const { fixture, page } = open(Medidas);
    button(page.querySelectorAll('article')[1], 'Editar').click();
    fixture.detectChanges();
    expect(page.querySelectorAll('form')).toHaveLength(1);
    expect(page.querySelectorAll('article')[1].nextElementSibling!.querySelector('form')).not.toBeNull();
    fill(page, 'Data', '2026-01-10');
    submit(page);
    const request = http.expectOne('/api/body-measurements/2');
    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toEqual({ ...empty, measuredOn: '2026-01-10', weightKg: 81, neckCm: 39.5 });
    request.flush({ title: 'Já existe um registro de medidas nesta data.' }, { status: 409, statusText: 'Conflict' });
    fixture.detectChanges();
    expect(page.querySelector('form [role="alert"]')!.textContent).toContain('Já existe um registro');
    expect(page.querySelectorAll('article')[1].textContent).toContain('10/02/2026');
  });

  it('mostra a evolução do peso e permite trocar a medida do gráfico', () => {
    const { fixture, page } = open(EvolucaoCorporal);
    const readout = () => page.querySelector('.readout')!.textContent!.replace(/\s+/g, ' ');
    expect(readout()).toContain('79,5 kg em 10/03/2026');
    expect(page.querySelectorAll('.metrics button')).toHaveLength(8);
    expect(button(page.querySelector('.metrics')!, 'Peso').textContent).toContain('−2,5 kg');
    expect(button(page, 'Coxa').disabled).toBe(true);
    page.querySelector('.chart')!.dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowLeft' }));
    fixture.detectChanges();
    expect(readout()).toContain('81 kg em 10/02/2026');
    button(page, 'Pescoço').click();
    fixture.detectChanges();
    expect(readout()).toContain('Pescoço');
    expect(readout()).toContain('39,5 cm em 10/02/2026');
    expect(button(page, 'Pescoço').getAttribute('aria-pressed')).toBe('true');
  });

  it('convida a registrar quando vazio e descarta os dados ao trocar de usuário', () => {
    const { fixture, page } = open(EvolucaoCorporal);
    user.set({ id: 'b', name: 'B', email: 'b@example.com' });
    fixture.detectChanges();
    expect(page.textContent).not.toContain('79,5');
    http.expectOne('/api/body-measurements').flush([]);
    fixture.detectChanges();
    expect(page.querySelector('.chart')).toBeNull();
    expect(page.textContent).toContain('Nenhuma medida registrada.');
  });
});
