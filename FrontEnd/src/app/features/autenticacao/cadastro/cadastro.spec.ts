import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, Subject, throwError } from 'rxjs';
import { RegisterResult } from '../../../core/auth/auth.gateway';
import { AuthService } from '../../../core/auth/auth.service';
import { Cadastro } from './cadastro';

describe('Cadastro', () => {
  const auth = { register: vi.fn(), registrationPolicy: vi.fn() };
  const validAccount = { name: 'Pessoa', email: 'pessoa@example.com', password: 'teste', confirmation: 'teste', terms: true };

  beforeEach(async () => {
    vi.clearAllMocks();
    await TestBed.configureTestingModule({
      imports: [Cadastro],
      providers: [
        provideRouter([]),
        { provide: AuthService, useValue: { ...auth, registrationPolicy: () => of({ terms: 'draft-1', privacyPolicy: 'draft-1', emailConfirmationRequired: true }) } },
      ],
    }).compileComponents();
  });

  it('valida campos obrigatórios e aceite dos termos', () => {
    const fixture = TestBed.createComponent(Cadastro);
    fixture.detectChanges();
    fixture.componentInstance.submit();
    fixture.detectChanges();
    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Informe seu nome.');
    expect(text).toContain('Informe seu e-mail.');
    expect(text).toContain('Informe sua senha.');
    expect(text).toContain('Confirme sua senha.');
    expect(text).toContain('É necessário aceitar os termos');
    expect(auth.register).not.toHaveBeenCalled();
  });

  it('impede e-mail inválido e confirmação de senha diferente', () => {
    const fixture = TestBed.createComponent(Cadastro);
    fixture.detectChanges();
    fixture.componentInstance.form.setValue({ ...validAccount, email: 'invalido', confirmation: 'outra' });
    fixture.componentInstance.submit();
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Informe um e-mail válido.');
    expect(fixture.nativeElement.textContent).toContain('As senhas não coincidem.');
    expect(auth.register).not.toHaveBeenCalled();
  });

  it('exibe erro para e-mail já cadastrado', () => {
    auth.register.mockReturnValue(of('email-taken'));
    const fixture = TestBed.createComponent(Cadastro);
    fixture.detectChanges();
    fixture.componentInstance.form.setValue(validAccount);
    fixture.componentInstance.submit();
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Este e-mail já está cadastrado.');
  });

  it('indica carregamento e evita envios repetidos', () => {
    const result = new Subject<RegisterResult>();
    auth.register.mockReturnValue(result);
    const fixture = TestBed.createComponent(Cadastro);
    fixture.detectChanges();
    fixture.componentInstance.form.setValue(validAccount);
    fixture.componentInstance.submit();
    fixture.componentInstance.submit();
    fixture.detectChanges();
    expect(auth.register).toHaveBeenCalledTimes(1);
    expect(fixture.nativeElement.querySelector('button[type="submit"]').disabled).toBe(true);
    expect(fixture.nativeElement.textContent).toContain('Criando conta...');
    result.next('email-taken');
    result.complete();
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('button[type="submit"]').disabled).toBe(false);
  });

  it('mostra o sucesso com confirmação pendente e limpa as senhas', () => {
    auth.register.mockReturnValue(of('created'));
    const fixture = TestBed.createComponent(Cadastro);
    fixture.detectChanges();
    fixture.componentInstance.form.setValue(validAccount);
    fixture.componentInstance.submit();
    fixture.detectChanges();
    expect(auth.register).toHaveBeenCalledWith({
      name: 'Pessoa',
      email: 'pessoa@example.com',
      password: 'teste',
      termsAccepted: true,
      termsVersion: 'draft-1',
      privacyPolicyVersion: 'draft-1',
    });
    expect(fixture.nativeElement.textContent).toContain('pendente de confirmação');
    expect(fixture.componentInstance.form.controls.password.value).toBe('');
    expect(fixture.componentInstance.form.controls.confirmation.value).toBe('');
  });

  it('informa falha inesperada sem indicar sucesso', () => {
    auth.register.mockReturnValue(throwError(() => new Error('falha')));
    const fixture = TestBed.createComponent(Cadastro);
    fixture.detectChanges();
    fixture.componentInstance.form.setValue(validAccount);
    fixture.componentInstance.submit();
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Não foi possível concluir o cadastro.');
    expect(fixture.componentInstance.success()).toBe(false);
  });

  it('informa que pode entrar e que a recuperação está indisponível', () => {
    auth.register.mockReturnValue(of('created-without-confirmation'));
    const fixture = TestBed.createComponent(Cadastro);
    fixture.detectChanges();
    fixture.componentInstance.form.setValue(validAccount);
    fixture.componentInstance.submit();
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Você já pode entrar');
    expect(fixture.nativeElement.textContent).toContain('recuperação de senha por e-mail está temporariamente indisponível');
  });
});