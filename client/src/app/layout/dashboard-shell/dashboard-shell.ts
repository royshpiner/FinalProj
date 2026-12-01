import { Component, computed, inject } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet, Router } from '@angular/router';
import { AuthApi } from '../../features/auth/auth-api';
@Component({
  imports: [RouterLink, RouterLinkActive, RouterOutlet],
  selector: 'app-dashboard-shell',
  styleUrl: './dashboard-shell.scss',
  templateUrl: './dashboard-shell.html',
})
export class DashboardShell {
  private readonly auth = inject(AuthApi);
  private readonly router = inject(Router);

  protected readonly currentUser = this.auth.currentUser;
  protected readonly roleLabel = computed(
    () => this.currentUser()?.roles.join(', ') ?? '',
  );
  protected signOut(): void {
    this.auth.clearSession();
    void this.router.navigateByUrl('/login', { replaceUrl: true });
  }
}
