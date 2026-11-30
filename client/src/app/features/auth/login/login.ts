import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { finalize } from 'rxjs';
import { AuthApi } from '../auth-api';

@Component({
  selector: 'app-login',
  imports: [ReactiveFormsModule],
  templateUrl: './login.html',
  styleUrl: './login.scss',
})
export class Login {
  private readonly auth = inject(AuthApi);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly form = inject(NonNullableFormBuilder).group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', Validators.required],
  });

  protected readonly email = this.form.controls.email;
  protected readonly password = this.form.controls.password;
  protected readonly submitting = signal(false);
  protected readonly errorMessage = signal('');
  protected readonly signedIn = signal(false);

  protected submit(): void {
    if (this.submitting()) {
      return;
    }

    this.errorMessage.set('');
    this.signedIn.set(false);
    this.email.setValue(this.email.value.trim());

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.submitting.set(true);

    this.auth.signIn(this.form.getRawValue())
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.submitting.set(false)),
      )
      .subscribe({
        next: () => {
          this.password.reset();
          this.signedIn.set(true);
        },
        error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
      });
  }

  private describeError(error: unknown): string {
    if (error instanceof HttpErrorResponse) {
      switch (error.status) {
        case 401:
          return 'The email address or password is incorrect.';
        case 429:
          return 'Too many attempts. Wait a moment and try again.';
      }
    }

    return 'Sign-in is currently unavailable. Please try again later.';
  }
}