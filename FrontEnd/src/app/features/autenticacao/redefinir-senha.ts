import { Component, inject, OnInit, signal } from '@angular/core';
import { AbstractControl, FormBuilder, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';

function passwordsMatch(control: AbstractControl): ValidationErrors | null {
  const password = control.get('password')?.value;
  const confirmation = control.get('confirmation')?.value;
  return password && confirmation && password !== confirmation ? { passwordsMismatch: true } : null;
}

@Component({
  selector: 'app-redefinir-senha',
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './redefinir-senha.html',
  styleUrls: ['./login/login.scss', './auth-flow.scss'],
})
export class RedefinirSenha implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly formBuilder = inject(FormBuilder);
  private readonly auth = inject(AuthService);
  readonly email = signal('');
  readonly token = signal('');
  readonly loading = signal(false);
  readonly completed = signal(false);
  readonly invalidLink = signal(false);
  readonly error = signal(false);
  readonly form = this.formBuilder.nonNullable.group({
    password: ['', [Validators.required, Validators.minLength(8)]],
    confirmation: ['', Validators.required],
  }, { validators: passwordsMatch });

  ngOnInit(): void {
    this.email.set(this.route.snapshot.queryParamMap.get('email') ?? '');
    this.token.set(this.route.snapshot.queryParamMap.get('token') ?? '');
    this.invalidLink.set(!this.email() || !this.token());
  }

  submit(): void {
    if (this.loading() || this.completed() || this.invalidLink()) return;
    this.error.set(false);
    this.form.markAllAsTouched();
    if (this.form.invalid) return;

    this.loading.set(true);
    this.auth.resetPassword(this.email(), this.token(), this.form.controls.password.value)
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: () => this.completed.set(true),
        error: () => this.error.set(true),
      });
  }
}