import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { of } from 'rxjs';
import { AuthService } from '../../../core/auth/auth.service';
import { GoogleIdentityService } from '../../../core/auth/google-identity.service';
import { GoogleSignIn } from './google-sign-in';

describe('GoogleSignIn', () => {
  const policy = { terms: 'terms-1', privacyPolicy: 'privacy-1', emailConfirmationRequired: true };
  const auth = {
    googleChallenge: vi.fn(),
    googleLogin: vi.fn(),
    registrationPolicy: vi.fn(),
  };
  let callback: ((response: { credential: string }) => void) | undefined;
  let observer: TestResizeObserver;
  const renderButton = vi.fn();

  class TestResizeObserver implements ResizeObserver {
    private target?: Element;
    constructor(private readonly callback: ResizeObserverCallback) { observer = this; }
    observe(target: Element): void { this.target = target; }
    unobserve(): void {}
    disconnect = vi.fn();
    emit(width: number): void {
      if (!this.target) throw new Error('Elemento não observado.');
      this.callback([{
        target: this.target,
        contentRect: new DOMRectReadOnly(0, 0, width, 44),
        borderBoxSize: [],
        contentBoxSize: [],
        devicePixelContentBoxSize: [],
      }], this);
    }
  }

  beforeEach(async () => {
    vi.clearAllMocks();
    callback = undefined;
    vi.stubGlobal('ResizeObserver', TestResizeObserver);
    auth.googleChallenge.mockReturnValue(of({ clientId: 'client', nonce: 'nonce' }));
    auth.registrationPolicy.mockReturnValue(of(policy));
    await TestBed.configureTestingModule({
      imports: [GoogleSignIn],
      providers: [
        provideRouter([]),
        { provide: AuthService, useValue: auth },
        { provide: GoogleIdentityService, useValue: { load: () => Promise.resolve({ id: {
          initialize: (config: { callback: (response: { credential: string }) => void }) => { callback = config.callback; },
          renderButton,
        } }) } },
      ],
    }).compileComponents();
    vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
  });

  afterEach(() => vi.unstubAllGlobals());

  it('ajusta a largura do botão Google quando o espaço disponível muda', async () => {
    const fixture = TestBed.createComponent(GoogleSignIn);
    fixture.detectChanges();
    await vi.waitFor(() => expect(callback).toBeDefined());

    observer.emit(320);
    await vi.waitFor(() => expect(renderButton).toHaveBeenLastCalledWith(expect.any(HTMLElement), expect.objectContaining({ width: 320 })));
    observer.emit(250);
    await vi.waitFor(() => expect(renderButton).toHaveBeenLastCalledWith(expect.any(HTMLElement), expect.objectContaining({ width: 250 })));
    observer.emit(450);
    await vi.waitFor(() => expect(renderButton).toHaveBeenLastCalledWith(expect.any(HTMLElement), expect.objectContaining({ width: 400 })));
    fixture.destroy();
    expect(observer.disconnect).toHaveBeenCalled();
  });

  it('pede aceite antes de criar conta e inicia sessão após confirmar', async () => {
    auth.googleLogin.mockReturnValueOnce(of({ kind: 'consent-required' }))
      .mockReturnValueOnce(of({ kind: 'authenticated', session: {} }));
    const fixture = TestBed.createComponent(GoogleSignIn);
    fixture.detectChanges();
    await vi.waitFor(() => expect(callback).toBeDefined());
    callback!({ credential: 'token' });
    fixture.detectChanges();
    const button = fixture.nativeElement.querySelector('.google-consent button') as HTMLButtonElement;
    expect(button.disabled).toBe(true);
    expect(auth.googleLogin).toHaveBeenCalledWith('token', undefined);
    const checkbox = fixture.nativeElement.querySelector('input[type="checkbox"]') as HTMLInputElement;
    checkbox.click();
    fixture.detectChanges();
    button.click();
    expect(auth.googleLogin).toHaveBeenLastCalledWith('token', policy);
    expect(TestBed.inject(Router).navigate).toHaveBeenCalledWith(['/home']);
  });

  it('orienta a entrar com senha quando o e-mail já existe', async () => {
    auth.googleLogin.mockReturnValue(of({ kind: 'existing-email' }));
    const fixture = TestBed.createComponent(GoogleSignIn);
    fixture.detectChanges();
    await vi.waitFor(() => expect(callback).toBeDefined());
    callback!({ credential: 'token' });
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Entre com e-mail e senha');
    expect(TestBed.inject(Router).navigate).not.toHaveBeenCalled();
  });
});
