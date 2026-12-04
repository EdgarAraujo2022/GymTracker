import { Component, inject, signal } from '@angular/core';
import { RouterLink, RouterOutlet } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { Sidebar } from '../sidebar/sidebar';

@Component({
  selector: 'app-main-layout',
  imports: [RouterLink, RouterOutlet, Sidebar],
  templateUrl: './main-layout.html',
  styleUrl: './main-layout.scss',
  host: { '(document:keydown.escape)': 'menuOpen.set(false)' },
})
export class MainLayout {
  readonly auth = inject(AuthService);
  readonly menuOpen = signal(false);
}