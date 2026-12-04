import { Component, inject, isDevMode, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';

@Component({
  selector: 'app-recuperar-senha',
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './recuperar-senha.html',
  styleUrls: ['./login/login.scss', './auth-flow.scss'],
})
export class RecuperarSenha {
  private readonly formBuilder = inject(FormBuilder);
  private readonly auth = inject(AuthService);
  readonly loading = signal(false);
  readonly sent = signal(false);
  readonly error = signal(false);
  readonly isDevelopment = isDevMode();
  readonly form = this.formBuilder.nonNullable.group({
    email: ['', [Validators.required, Validators.email]],
  });

  submit(): void {
    if (this.loading() || this.sent()) return;
    this.error.set(false);
    this.form.markAllAsTouched();
    if (this.form.invalid) return;

    this.loading.set(true);
    this.auth.requestPasswordReset(this.form.controls.email.value.trim())
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: () => this.sent.set(true),
        error: () => this.error.set(true),
      });
  }
}