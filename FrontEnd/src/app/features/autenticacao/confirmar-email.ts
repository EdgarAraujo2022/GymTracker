import { Component, inject, OnInit, signal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';

@Component({
  selector: 'app-confirmar-email',
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './confirmar-email.html',
  styleUrls: ['./login/login.scss', './auth-flow.scss'],
})
export class ConfirmarEmail implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly formBuilder = inject(FormBuilder);
  private readonly auth = inject(AuthService);
  readonly state = signal<'loading' | 'confirmed' | 'invalid'>('loading');
  readonly resending = signal(false);
  readonly resendSent = signal(false);
  readonly resendError = signal<'unavailable' | 'unexpected' | null>(null);
  readonly form = this.formBuilder.nonNullable.group({
    email: ['', [Validators.required, Validators.email]],
  });

  ngOnInit(): void {
    const userId = this.route.snapshot.queryParamMap.get('userId');
    const token = this.route.snapshot.queryParamMap.get('token');
    if (!userId || !token) {
      this.state.set('invalid');
      return;
    }

    this.auth.confirmEmail(userId, token).subscribe({
      next: () => this.state.set('confirmed'),
      error: () => this.state.set('invalid'),
    });
  }

  resend(): void {
    if (this.resending()) return;
    this.resendError.set(null);
    this.form.markAllAsTouched();
    if (this.form.invalid) return;

    this.resending.set(true);
    this.auth.resendConfirmation(this.form.controls.email.value.trim())
      .pipe(finalize(() => this.resending.set(false)))
      .subscribe({
        next: () => this.resendSent.set(true),
        error: (error: unknown) => this.resendError.set(error instanceof HttpErrorResponse && error.status === 503 ? 'unavailable' : 'unexpected'),
      });
  }
}