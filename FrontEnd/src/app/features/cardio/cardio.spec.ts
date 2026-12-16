import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { firstValueFrom } from 'rxjs';
import { routes } from '../../app.routes';
import { AUTH_GATEWAY } from '../../core/auth/auth.gateway';
import { AuthService } from '../../core/auth/auth.service';
import { MockAuthGateway } from '../../data-access/mocks/mock-auth.gateway';

describe('Cardio', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      providers: [provideRouter(routes), provideHttpClient(), provideHttpClientTesting(),
        { provide: AUTH_GATEWAY, useClass: MockAuthGateway }],
    }).compileComponents();
    await firstValueFrom(TestBed.inject(AuthService).login('teste@workouttracker.local', 'teste'));
  });

  it('retoma cardio pausado e solicita confirmação antes de descartar', async () => {
    const harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/cardio');
    const http = TestBed.inject(HttpTestingController);
    const paused = {
      id: 8, exerciseId: 1, exerciseName: 'Esteira', imageReference: null,
      startedAt: '2026-12-09T08:00:00Z', runningSince: null, finishedAt: null,
      elapsedTicks: 1200000000, serverNow: '2026-12-09T08:10:00Z', distanceKm: null, observation: null,
    };
    http.expectOne('/api/cardio/exercises').flush([{ id: 1, name: 'Esteira', imageReference: null }]);
    http.expectOne('/api/cardio/active').flush(paused);
    harness.detectChanges();
    const page = harness.routeNativeElement as HTMLElement;
    expect(page.textContent).toContain('00:02:00');
    const button = (label: string) => [...page.querySelectorAll<HTMLButtonElement>('button')].find(item => item.textContent?.trim() === label)!;
    button('Retomar').click();
    http.expectOne('/api/cardio/8/resume').flush({ ...paused, runningSince: paused.serverNow });
    harness.detectChanges();
    expect(page.textContent).toContain('EM ANDAMENTO');
    button('Descartar').click();
    harness.detectChanges();
    http.expectNone('/api/cardio/8');
    expect(page.textContent).toContain('Os dados serão removidos');
    button('Confirmar descarte').click();
    const request = http.expectOne('/api/cardio/8');
    expect(request.request.method).toBe('DELETE');
    request.flush(null, { status: 204, statusText: 'No Content' });
    http.verify({ ignoreCancelled: true });
  });

  it('envia a duração manual com distância e observação opcionais', async () => {
    const harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/cardio');
    const http = TestBed.inject(HttpTestingController);
    http.expectOne('/api/cardio/exercises').flush([{ id: 1, name: 'Esteira', imageReference: null }]);
    http.expectOne('/api/cardio/active').flush(null);
    harness.detectChanges();
    const page = harness.routeNativeElement as HTMLElement;
    [...page.querySelectorAll<HTMLButtonElement>('button')].find(item => item.textContent?.trim() === 'Registro manual')!.click();
    harness.detectChanges();
    const select = page.querySelector<HTMLSelectElement>('select')!;
    select.value = select.options[1].value;
    select.dispatchEvent(new Event('change'));
    const minutes = page.querySelector<HTMLInputElement>('[formcontrolname="minutes"]')!;
    minutes.value = '15';
    minutes.dispatchEvent(new Event('input'));
    harness.detectChanges();
    page.querySelector<HTMLFormElement>('form')!.dispatchEvent(new Event('submit'));
    const request = http.expectOne('/api/cardio/manual');
    expect(request.request.body).toEqual({ exerciseId: 1, durationSeconds: 900, distanceKm: null, observation: null });
    request.flush({ id: 9, exerciseId: 1, exerciseName: 'Esteira', imageReference: null,
      startedAt: '2026-12-09T08:00:00Z', runningSince: null, finishedAt: '2026-12-09T08:00:00Z',
      elapsedTicks: 9000000000, serverNow: '2026-12-09T08:00:00Z', distanceKm: null, observation: null, estimatedCalories: 86 });
    harness.detectChanges();
    expect(page.textContent).toContain('86 kcal');
    expect(page.textContent).toContain('Concluído em 09/12/2026 às 08:00 UTC');
    http.verify({ ignoreCancelled: true });
  });
});
