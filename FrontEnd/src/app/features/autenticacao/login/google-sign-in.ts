import { AfterViewInit, Component, DestroyRef, ElementRef, inject, signal, viewChild } from '@angular/core';
import { ReactiveFormsModule, FormControl, Validators } from '@angular/forms';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { AuthService } from '../../../core/auth/auth.service';
import { RegistrationPolicy } from '../../../core/auth/auth.gateway';
import { GoogleIdentityService } from '../../../core/auth/google-identity.service';

@Component({
  selector: 'app-google-sign-in',
  imports: [ReactiveFormsModule],
  template: `
    <div #button class="google-button"></div>
    @if (error()) { <p class="google-error" role="alert">{{ error() }}</p><button type="button" class="google-retry" (click)="start()">Tentar novamente</button> }
    @if (policy()) {
      <div class="google-consent">
        <p>Para criar sua conta, leia e aceite os documentos:</p>
        <p><a href="/legal/termos-de-uso.md" target="_blank" rel="noreferrer">Termos de Uso</a> · <a href="/legal/politica-de-privacidade.md" target="_blank" rel="noreferrer">Política de Privacidade</a></p>
        <label><input type="checkbox" [formControl]="terms"> Aceito os termos e a política de privacidade.</label>
        <button type="button" (click)="completeRegistration()" [disabled]="terms.invalid || busy()">Criar conta com Google</button>
      </div>
    }
  `,
  styles: [`
    :host { display: block; min-width: 0; }
    .google-button { display: flex; align-items: center; justify-content: center; min-height: 40px; }
    .google-error { color: #ac4133; font-size: 12px; }
    .google-retry { color: #056d5e; background: none; border: 0; padding: 4px 0; cursor: pointer; }
    .google-consent { display: grid; gap: 8px; margin-top: 12px; font-size: 12px; line-height: 1.4; }
    .google-consent p { margin: 0; }
    .google-consent a { color: #056d5e; }
    .google-consent label { display: flex; align-items: flex-start; gap: 8px; }
    .google-consent input { width: auto; height: auto; }
    .google-consent button { padding: 10px; border: 0; border-radius: 4px; background: #056d5e; color: white; }
    .google-consent button:disabled { opacity: .6; }
  `],
})
export class GoogleSignIn implements AfterViewInit {
  private readonly auth = inject(AuthService);
  private readonly google = inject(GoogleIdentityService);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly button = viewChild.required<ElementRef<HTMLElement>>('button');
  private resizeObserver?: ResizeObserver;
  private renderFrame?: number;
  private credential: string | null = null;
  readonly policy = signal<RegistrationPolicy | null>(null);
  readonly error = signal<string | null>(null);
  readonly busy = signal(false);
  readonly terms = new FormControl(false, { nonNullable: true, validators: Validators.requiredTrue });

  constructor() {
    this.destroyRef.onDestroy(() => {
      this.resizeObserver?.disconnect();
      if (this.renderFrame !== undefined) cancelAnimationFrame(this.renderFrame);
    });
  }

  ngAfterViewInit(): void { void this.start(); }

  async start(): Promise<void> {
    this.error.set(null);
    this.policy.set(null);
    this.credential = null;
    this.terms.reset();
    this.resizeObserver?.disconnect();
    if (this.renderFrame !== undefined) cancelAnimationFrame(this.renderFrame);
    this.renderFrame = undefined;
    this.button().nativeElement.replaceChildren();
    try {
      const challenge = await firstValueFrom(this.auth.googleChallenge().pipe(takeUntilDestroyed(this.destroyRef)));
      if (this.destroyRef.destroyed) return;
      const google = await this.google.load();
      if (this.destroyRef.destroyed) return;
      google.id.initialize({
        client_id: challenge.clientId,
        nonce: challenge.nonce,
        callback: response => this.signIn(response.credential),
      });
      const element = this.button().nativeElement;
      let renderedWidth = 0;
      this.resizeObserver = new ResizeObserver(entries => {
        const width = Math.min(400, Math.floor(entries[0].contentRect.width));
        if (width <= 0 || width === renderedWidth) return;
        renderedWidth = width;
        if (this.renderFrame !== undefined) cancelAnimationFrame(this.renderFrame);
        this.renderFrame = requestAnimationFrame(() => {
          this.renderFrame = undefined;
          element.replaceChildren();
          google.id.renderButton(element, { theme: 'outline', size: 'large', text: 'signin_with', width });
        });
      });
      this.resizeObserver.observe(element);
    } catch {
      if (!this.destroyRef.destroyed) this.error.set('Não foi possível iniciar o acesso com Google.');
    }
  }

  completeRegistration(): void {
    if (this.terms.invalid || !this.credential || !this.policy() || this.busy()) return;
    this.signIn(this.credential, this.policy()!);
  }

  private signIn(credential: string, policy?: RegistrationPolicy): void {
    if (this.busy()) return;
    this.busy.set(true);
    this.error.set(null);
    this.auth.googleLogin(credential, policy).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: result => {
        this.busy.set(false);
        if (result.kind === 'authenticated') {
          this.credential = null;
          void this.router.navigate(['/home']);
        } else if (result.kind === 'existing-email') {
          this.credential = null;
          this.policy.set(null);
          this.error.set('Este e-mail já possui uma conta. Entre com e-mail e senha.');
        } else {
          this.credential = credential;
          this.auth.registrationPolicy().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
            next: versions => this.policy.set(versions),
            error: () => this.error.set('Não foi possível carregar os termos. Tente novamente.'),
          });
        }
      },
      error: () => {
        this.busy.set(false);
        this.credential = null;
        this.policy.set(null);
        this.error.set('Não foi possível entrar com Google. Tente novamente.');
      },
    });
  }
}
