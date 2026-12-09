import { Component, inject, isDevMode, OnInit, signal } from '@angular/core';
import { AbstractControl, FormBuilder, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthService } from '../../../core/auth/auth.service';
import { RegistrationPolicy } from '../../../core/auth/auth.gateway';

function passwordsMatch(control: AbstractControl): ValidationErrors | null {
  const password = control.get('password')?.value;
  const confirmation = control.get('confirmation')?.value;
  return password && confirmation && password !== confirmation ? { passwordsMismatch: true } : null;
}

@Component({
  selector: 'app-cadastro',
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './cadastro.html',
  styleUrls: ['../login/login.scss', './cadastro.scss'],
})
export class Cadastro implements OnInit {
  private readonly formBuilder = inject(FormBuilder);
  private readonly auth = inject(AuthService);
  readonly loading = signal(false);
  readonly success = signal(false);
  readonly confirmationRequired = signal(true);
  readonly error = signal<'email-taken' | 'unexpected' | null>(null);
  readonly policy = signal<RegistrationPolicy | null>(null);
  readonly policyError = signal(false);
  readonly isDevelopment = isDevMode();
  readonly form = this.formBuilder.nonNullable.group({
    name: ['', [Validators.required, Validators.pattern(/\S/)]],
    email: ['', [Validators.required, Validators.email]],
    password: ['', Validators.required],
    confirmation: ['', Validators.required],
    terms: [false, Validators.requiredTrue],
  }, { validators: passwordsMatch });

  ngOnInit(): void {
    this.auth.registrationPolicy().subscribe({
      next: policy => this.policy.set(policy),
      error: () => this.policyError.set(true),
    });
  }

  submit(): void {
    if (this.loading() || this.success()) return;
    this.error.set(null);
    this.form.markAllAsTouched();
    if (this.form.invalid) return;
    const policy = this.policy();
    if (!policy) {
      this.policyError.set(true);
      return;
    }

    this.loading.set(true);
    const { name, email, password, terms } = this.form.getRawValue();
    this.auth.register({
      name: name.trim(),
      email: email.trim(),
      password,
      termsAccepted: terms,
      termsVersion: policy.terms,
      privacyPolicyVersion: policy.privacyPolicy,
    })
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: (result) => {
          if (result === 'email-taken') this.error.set('email-taken');
          else {
            this.confirmationRequired.set(result === 'created');
            this.form.controls.password.reset();
            this.form.controls.confirmation.reset();
            this.success.set(true);
          }
        },
        error: () => this.error.set('unexpected'),
      });
  }
}