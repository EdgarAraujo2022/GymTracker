import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { of } from 'rxjs';
import { AuthService } from '../../../core/auth/auth.service';
import { Login } from './login';

describe('Login', () => {
  const auth = { login: vi.fn() };

  beforeEach(async () => {
    vi.clearAllMocks();
    await TestBed.configureTestingModule({
      imports: [Login],
      providers: [
        { provide: AuthService, useValue: auth },
        provideRouter([]),
      ],
    }).compileComponents();
    vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
  });

  it('exibe validações e não envia formulário inválido', () => {
    const fixture = TestBed.createComponent(Login);
    fixture.componentInstance.submit();
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Informe seu e-mail.');
    expect(fixture.nativeElement.textContent).toContain('Informe sua senha.');
    expect(auth.login).not.toHaveBeenCalled();
  });

  it('apresenta erro genérico para login inválido', () => {
    auth.login.mockReturnValue(of(false));
    const fixture = TestBed.createComponent(Login);
    fixture.componentInstance.form.setValue({ email: 'outro@exemplo.com', password: 'teste' });
    fixture.componentInstance.submit();
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('E-mail ou senha inválidos.');
    expect(TestBed.inject(Router).navigate).not.toHaveBeenCalled();
  });

  it('direciona para a home após login', () => {
    auth.login.mockReturnValue(of(true));
    const fixture = TestBed.createComponent(Login);
    fixture.componentInstance.form.setValue({ email: 'teste@workouttracker.local', password: 'teste' });
    fixture.componentInstance.submit();
    expect(TestBed.inject(Router).navigate).toHaveBeenCalledWith(['/home']);
  });

  it('permite mostrar e ocultar a senha', () => {
    const fixture = TestBed.createComponent(Login);
    fixture.detectChanges();
    const input = fixture.nativeElement.querySelector('#password') as HTMLInputElement;
    const button = fixture.nativeElement.querySelector('.show-password') as HTMLButtonElement;
    expect(input.type).toBe('password');
    button.click();
    fixture.detectChanges();
    expect(input.type).toBe('text');
    button.click();
    fixture.detectChanges();
    expect(input.type).toBe('password');
  });

});

describe('Avisos de sessão no login', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [
      provideRouter([{ path: 'entrar', component: Login }]),
      { provide: AuthService, useValue: { login: vi.fn() } },
    ] });
  });

  it('explica quando a sessão expirou', async () => {
    const harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/entrar?motivo=sessao-expirada', Login);
    expect(harness.routeNativeElement?.textContent).toContain('Sua sessão expirou. Entre novamente');
  });

  it('distingue falha de conexão ao verificar a sessão', async () => {
    const harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/entrar?motivo=indisponivel', Login);
    expect(harness.routeNativeElement?.textContent).toContain('Não foi possível verificar sua sessão');
    expect(harness.routeNativeElement?.textContent).not.toContain('Sua sessão expirou');
  });
});