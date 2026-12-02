import { HttpClient, HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { MessageBoard } from '../../../layout/message-board/message-board';
import { MessageBoardState } from '../../../layout/message-board/message-board-state';
import { User } from '../user';
import { AuthApi } from '../../auth/auth-api';

@Component({
  imports: [RouterLink, MessageBoard, ReactiveFormsModule],
  selector: 'app-users',
  templateUrl: './users.html',
  styleUrl: './users.scss',
})
export class Users {
  private readonly http = inject(HttpClient);
  private readonly destroyRef = inject(DestroyRef);
  private editingUserId: string | null = null;
  protected readonly signedInUser = inject(AuthApi).currentUser;
  protected readonly userToRemove = signal<User | null>(null);
  protected readonly removingUser = signal(false);
  protected readonly removeError = signal('');

  protected openRemoveDialog(user: User, dialog: HTMLDialogElement): void {
    this.removeError.set('');
    this.userToRemove.set(user);
    dialog.showModal();
  }

  protected readonly boardVisible = inject(MessageBoardState).visible;

  protected readonly users = httpResource<User[]>(() => ({
    url: '/api/users',
    timeout: 15_000,
  }));

  protected readonly searchTerm = signal('');

  protected readonly filteredUsers = computed(() => {
    if (!this.users.hasValue()) {
      return [];
    }

    const term = this.searchTerm().trim().toLowerCase();

    return this.users.value().filter((user) => {
      const searchableFields = [
        user.username,
        user.firstName,
        user.lastName,
        user.email,
        `${user.firstName} ${user.lastName}`,
        ...user.roles,
        ...user.segments,
      ];

      return searchableFields.some((field) => field.toLowerCase().includes(term));
    });
  });

  protected readonly editForm = inject(NonNullableFormBuilder).group({
    username: '',
    firstName: '',
    lastName: '',
    email: ['', Validators.email],
  });
  protected readonly savingEdit = signal(false);
  protected readonly editError = signal('');

  protected openEditDialog(user: User, dialog: HTMLDialogElement): void {
    this.editingUserId = user.id;
    this.editError.set('');
    this.editForm.reset({
      username: user.username,
      firstName: user.firstName,
      lastName: user.lastName,
      email: user.email,
    });
    dialog.showModal();
  }

  protected onDialogCancel(event: Event, pending: boolean): void {
    if (pending) {
      event.preventDefault();
    }
  }

  protected saveEdit(dialog: HTMLDialogElement): void {
    const userId = this.editingUserId;
    if (!userId || !dialog.open || this.savingEdit()) {
      return;
    }

    const { username, firstName, lastName, email } = this.editForm.getRawValue();
    const profile = {
      username: username.trim(),
      firstName: firstName.trim(),
      lastName: lastName.trim(),
      email: email.trim(),
    };
    this.editForm.setValue(profile);
    this.editError.set('');

    if (this.editForm.invalid) {
      this.editError.set('Fill in all four fields and check the email address and field lengths.');
      return;
    }

    this.savingEdit.set(true);
    this.editForm.disable();
    this.http
      .put<void>(`/api/users/${userId}`, profile, { timeout: 15_000 })
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => {
          this.editForm.enable();
          this.savingEdit.set(false);
        }),
      )
      .subscribe({
        next: () => {
          dialog.close();
          this.users.reload();
        },
        error: (error: unknown) => this.editError.set(this.describeEditError(error)),
      });
  }

  protected removeUser(dialog: HTMLDialogElement, search: HTMLInputElement): void {
    const user = this.userToRemove();
    if (!user || !dialog.open || this.removingUser() || user.id === this.signedInUser()?.userId) {
      return;
    }

    this.removeError.set('');
    this.removingUser.set(true);

    const finish = () => {
      dialog.close();
      search.focus();
      this.users.reload();
    };

    this.http
      .delete<void>(`/api/users/${user.id}`, { timeout: 15_000 })
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.removingUser.set(false)),
      )
      .subscribe({
        next: finish,
        error: (error: unknown) => {
          if (error instanceof HttpErrorResponse && error.status === 404) {
            finish();
            return;
          }

          this.removeError.set('Could not remove this user. Please try again.');
        },
      });
  }

  private describeEditError(error: unknown): string {
    if (error instanceof HttpErrorResponse) {
      switch (error.status) {
        case 400:
          return 'Check the names and email address and try again.';
        case 404:
          return 'This user could not be found.';
        case 409:
          return 'The username or email address is already in use.';
      }
    }

    return 'Could not save the changes. Please try again.';
  }
}
