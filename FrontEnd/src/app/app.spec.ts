import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { firstValueFrom } from 'rxjs';
import { App } from './app';
import { routes } from './app.routes';
import { AUTH_GATEWAY } from './core/auth/auth.gateway';
import { AuthService } from './core/auth/auth.service';
import { MockAuthGateway } from './data-access/mocks/mock-auth.gateway';
import { FinishedWorkout } from './features/execucao-treino/finished-workout';
import { TEST_GROUPS, TEST_HOME } from './data-access/mocks/workout-api.fixtures';

describe('Navegação autenticada', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [App],
      providers: [provideRouter(routes), provideHttpClient(), provideHttpClientTesting(), { provide: AUTH_GATEWAY, useClass: MockAuthGateway }],
    }).compileComponents();
  });

  it('redireciona usuários não autenticados para o login', async () => {
    const harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/home');
    expect(harness.routeNativeElement?.textContent).toContain('Bom ter você');
  });

  it('permite acesso após login e bloqueia após logout', async () => {
    const auth = TestBed.inject(AuthService);
    expect(await firstValueFrom(auth.login('teste@workouttracker.local', 'teste'))).toBe(true);
    const harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/home');
    expect(harness.routeNativeElement?.textContent).toContain('Seu espaço de treinamento');
    auth.logout();
    await harness.navigateByUrl('/entrar');
    await harness.navigateByUrl('/home');
    expect(harness.routeNativeElement?.textContent).toContain('Bom ter você');
  });

  it('rejeita credenciais simuladas inválidas', async () => {
    const auth = TestBed.inject(AuthService);
    expect(await firstValueFrom(auth.login('outro@exemplo.com', 'teste'))).toBe(false);
    expect(auth.user()).toBeNull();
  });

  it('abre e fecha o menu e encerra a sessão', async () => {
    await firstValueFrom(TestBed.inject(AuthService).login('teste@workouttracker.local', 'teste'));
    const harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/home');
    const element = harness.routeNativeElement as HTMLElement;
    (element.querySelector('.menu-toggle') as HTMLButtonElement).click();
    harness.fixture.detectChanges();
    await harness.fixture.whenStable();
    expect(element.querySelector('.sidebar')).toBeTruthy();
    expect(element.querySelector('nav a.active')?.textContent).toContain('Home');
    (element.querySelector('.backdrop') as HTMLButtonElement).click();
    harness.fixture.detectChanges();
    expect(element.querySelector('.sidebar')).toBeNull();
    (element.querySelector('.menu-toggle') as HTMLButtonElement).click();
    harness.fixture.detectChanges();
    (element.querySelector('.logout') as HTMLButtonElement).click();
    await harness.fixture.whenStable();
    expect(TestBed.inject(AuthService).user()).toBeNull();
    expect(harness.routeNativeElement?.textContent).toContain('Bom ter você');
  });

  it('mostra dados reais da Home e oferece retomada pelo ID da execução', async () => {
    const { harness, http, element } = await openHome();
    expect(harness.routeNativeElement?.textContent).not.toContain('Demonstração');
    expect(harness.routeNativeElement?.querySelector('.workout-item')?.getAttribute('href')).toBe('/execucao/31');
    expect(harness.routeNativeElement?.textContent).toContain('6 treinos ativos');
    expect(harness.routeNativeElement?.querySelector('#calendar-title')?.textContent).toContain('Calendário');
    expect(element.querySelector('[aria-label="Administrar treinos"]')?.getAttribute('href')).toBe('/grupos-treino/1/treinos');
    expect(element.querySelector('select')).toBeNull();
    expect(element.querySelector('[aria-label="Trocar grupo de treino"]')?.getAttribute('aria-expanded')).toBe('false');
    http.verify({ ignoreCancelled: true });
  });

  it('abre a troca sob demanda e cancela a escolha sem alterar o grupo', async () => {
    const { harness, http, element } = await openHome([
      ...TEST_GROUPS, { ...TEST_GROUPS[0], id: 2, name: 'Outra rotina', isCurrent: false },
    ]);
    const toggle = element.querySelector<HTMLButtonElement>('[aria-label="Trocar grupo de treino"]')!;
    toggle.click();
    harness.detectChanges();
    expect(toggle.getAttribute('aria-expanded')).toBe('true');
    const select = element.querySelector<HTMLSelectElement>('#group')!;
    expect(select.options).toHaveLength(2);
    expect(select.options[1].textContent).toContain('Outra rotina');
    select.value = select.options[1].value;
    select.dispatchEvent(new Event('change'));
    harness.detectChanges();
    http.expectNone(request => request.method === 'PUT');
    expect(element.querySelector('.group-details h4')?.textContent).toBe('Rotina');
    element.querySelector<HTMLButtonElement>('.group-switch-actions button[type="button"]')!.click();
    harness.detectChanges();
    expect(element.querySelector('#group-switcher')).toBeNull();
    toggle.click();
    harness.detectChanges();
    expect(element.querySelector<HTMLSelectElement>('#group')?.selectedOptions[0].textContent).toBe('Selecione um grupo');
    http.expectNone(request => request.method === 'PUT');
    http.verify({ ignoreCancelled: true });
  });

  it('aplica a troca somente ao confirmar, preserva a escolha na falha e fecha após sucesso', async () => {
    const otherGroup = { ...TEST_GROUPS[0], id: 2, name: 'Outra rotina', isCurrent: false };
    const { harness, http, element } = await openHome([...TEST_GROUPS, otherGroup]);
    element.querySelector<HTMLButtonElement>('[aria-label="Trocar grupo de treino"]')!.click();
    harness.detectChanges();
    const select = element.querySelector<HTMLSelectElement>('#group')!;
    const apply = element.querySelector<HTMLButtonElement>('.group-switch-actions .apply')!;
    expect(apply.disabled).toBe(true);
    select.value = select.options[1].value;
    select.dispatchEvent(new Event('change'));
    harness.detectChanges();
    expect(apply.disabled).toBe(false);
    apply.click();
    harness.detectChanges();
    expect(element.querySelector('.group-switcher fieldset:disabled')).not.toBeNull();
    const failed = http.expectOne('/api/workout-groups/2/current');
    expect(failed.request.method).toBe('PUT');
    failed.flush({}, { status: 500, statusText: 'Erro' });
    harness.detectChanges();
    expect(element.querySelector('[role="alert"]')?.textContent).toContain('Não foi possível salvar');
    expect(element.querySelector('#group-switcher')).not.toBeNull();
    expect(select.selectedOptions[0].textContent).toContain('Outra rotina');
    expect(element.querySelector('.group-details h4')?.textContent).toBe('Rotina');

    apply.click();
    http.expectOne('/api/workout-groups/2/current').flush({ ...otherGroup, isCurrent: true });
    harness.detectChanges();
    http.expectOne('/api/workout-groups').flush([{ ...TEST_GROUPS[0], isCurrent: false }, { ...otherGroup, isCurrent: true }]);
    http.expectOne(request => request.url.startsWith('/api/home?')).flush({
      ...TEST_HOME, currentWorkoutGroup: { ...TEST_HOME.currentWorkoutGroup!, id: 2, name: 'Outra rotina' },
    });
    harness.detectChanges();
    expect(element.querySelector('#group-switcher')).toBeNull();
    expect(element.querySelector('.group-details h4')?.textContent).toBe('Outra rotina');
    expect(element.querySelector('[aria-label="Administrar treinos"]')?.getAttribute('href')).toBe('/grupos-treino/2/treinos');
    http.verify({ ignoreCancelled: true });
  });

  it('informa quando não há outro grupo ativo para escolher', async () => {
    const { harness, http, element } = await openHome();
    element.querySelector<HTMLButtonElement>('[aria-label="Trocar grupo de treino"]')!.click();
    harness.detectChanges();
    expect(element.querySelector('#group-switcher')?.textContent).toContain('Não há outros grupos ativos.');
    expect(element.querySelector('#group-switcher a')).toBeNull();
    expect(element.querySelector('select')).toBeNull();
    expect(element.querySelector('.group-switch-actions .apply')).toBeNull();
    http.expectNone(request => request.method === 'PUT');
    http.verify({ ignoreCancelled: true });
  });

  it('distingue treino e cardio no calendário mesmo com IDs iguais', async () => {
    const now = new Date();
    const completedAt = new Date(Date.UTC(now.getUTCFullYear(), now.getUTCMonth(), 15, 10)).toISOString();
    const response = { ...TEST_HOME, calendar: [
      { executionId: 7, workoutName: 'Treino A', completedAt, type: 'Workout' as const },
      { executionId: 7, workoutName: 'Esteira', completedAt, type: 'Cardio' as const },
    ] };
    const { harness, http, element } = await openHome(TEST_GROUPS, response);
    const day = [...element.querySelectorAll<HTMLButtonElement>('.days button')].find(button => button.textContent?.trim() === '15')!;
    day.click();
    harness.detectChanges();
    const links = [...element.querySelectorAll<HTMLAnchorElement>('.day-activities a')];
    expect(links.map(link => link.getAttribute('href'))).toEqual(['/execucao/7', '/cardio/7']);
    expect(links[0].textContent).toContain('Treino: Treino A');
    expect(links[1].textContent).toContain('Cardio: Esteira');
    http.verify({ ignoreCancelled: true });
  });

  it('mostra o resumo do treino finalizado e permite fechá-lo', async () => {
    const { harness, element } = await openHome(TEST_GROUPS, TEST_HOME, { name: 'Treino A', calories: 300, hasSets: true });
    expect(element.querySelector('.finished')?.textContent).toContain('300 kcal');
    element.querySelector<HTMLButtonElement>('.finished button')!.click();
    harness.detectChanges();
    expect(element.querySelector('.finished')).toBeNull();
  });

  it('sugere registrar o peso quando não há estimativa', async () => {
    const { element } = await openHome(TEST_GROUPS, TEST_HOME, { name: 'Treino A', calories: null, hasSets: true });
    expect(element.querySelector('.finished a')?.getAttribute('href')).toBe('/medidas');
  });

  async function openHome(groups = TEST_GROUPS, response = TEST_HOME, finishedWorkout?: FinishedWorkout) {
    await firstValueFrom(TestBed.inject(AuthService).login('teste@workouttracker.local', 'teste'));
    const harness = await RouterTestingHarness.create();
    // O layout já precisa estar aberto, como ocorre ao sair da execução.
    if (finishedWorkout) await harness.navigateByUrl('/medidas');
    await TestBed.inject(Router).navigateByUrl('/home', { state: { finishedWorkout } });
    harness.detectChanges();
    const http = TestBed.inject(HttpTestingController);
    http.match('/api/workout-groups').forEach(request => request.flush(groups));
    http.expectOne(request => request.url.startsWith('/api/home?')).flush(response);
    http.expectOne('/api/body-measurements').flush([]);
    harness.fixture.detectChanges();
    return { harness, http, element: harness.routeNativeElement as HTMLElement };
  }
});
