import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { TEST_GROUPS, TEST_HOME } from '../../data-access/mocks/workout-api.fixtures';
import { Home } from './home';

describe('Home: exclusão e reset', () => {
  function setup() {
    TestBed.configureTestingModule({ providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting(),
      { provide: AuthService, useValue: { user: signal({ id: 'a', name: 'A', email: 'a@example.com' }) } }] });
    const http = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(Home);
    fixture.detectChanges();
    http.match('/api/workout-groups').forEach(request => request.flush(TEST_GROUPS));
    http.expectOne(request => request.url.startsWith('/api/home?')).flush({ ...TEST_HOME, canResetCycle: true, canAdvanceCycle: true });
    fixture.detectChanges();
    const page = fixture.nativeElement as HTMLElement;
    const click = (label: string) => {
      const button = [...page.querySelectorAll('button')].find(item => item.textContent?.trim() === label);
      button!.click();
      fixture.detectChanges();
    };
    return { http, fixture, page, click };
  }

  it('só exclui o registro do dia após confirmar', () => {
    const { http, fixture, page, click } = setup();
    fixture.componentInstance.selectDay('2026-12-01');
    fixture.detectChanges();
    const trash = page.querySelector<HTMLButtonElement>('.delete-activity')!;
    trash.click();
    fixture.detectChanges();
    expect(page.querySelector('[role="alertdialog"]')?.textContent).toContain('pendente');
    click('Cancelar');
    expect(page.querySelector('[role="alertdialog"]')).toBeNull();
    http.expectNone('/api/workout-executions/30');
    trash.click();
    fixture.detectChanges();
    click('Excluir registro');
    http.expectOne('/api/workout-executions/30').flush(null);
    fixture.detectChanges();
    expect(page.querySelector('[role="alertdialog"]')).toBeNull();
  });

  it('só reseta o ciclo após confirmar', () => {
    const { http, page, click } = setup();
    click('Resetar ciclo');
    http.expectNone('/api/home/workout-groups/1/cycle/reset');
    expect(page.querySelector('[role="alertdialog"]')?.textContent).toContain('Ciclo 1');
    click('Confirmar reset');
    http.expectOne('/api/home/workout-groups/1/cycle/reset').flush(null);
  });

  it('inicia o próximo ciclo sem resetar a contagem', () => {
    const { http, click } = setup();
    click('Iniciar próximo ciclo');
    http.expectOne('/api/home/workout-groups/1/cycle/next').flush(null);
    http.expectNone('/api/home/workout-groups/1/cycle/reset');
  });
});
