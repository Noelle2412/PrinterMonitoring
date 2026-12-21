import { Component } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';

@Component({
  imports: [RouterLink, RouterLinkActive, RouterOutlet],
  selector: 'app-root',
  styleUrl: './app.scss',
  template: `
    <div class="app-shell">
      <aside class="sidebar">
        <a class="brand" routerLink="/" aria-label="Pressline home">
          <span class="brand-mark" aria-hidden="true">P</span>
          <span class="brand-name">pressline<span>.</span></span>
        </a>
        <div class="sidebar-label">WORKSPACE</div>
        <nav class="side-nav" aria-label="Main navigation">
          <a class="nav-link" routerLink="/" routerLinkActive="nav-link-active" [routerLinkActiveOptions]="{ exact: true }">
            <span class="nav-icon" aria-hidden="true">&#9635;</span><span>Printers</span>
          </a>
        </nav>
        <div class="sidebar-bottom">
          <div class="sidebar-online"><span class="online-pulse"></span><span>Monitoring active</span></div>
          <div class="sidebar-version">PRINTER MONITORING <span>v1.0</span></div>
        </div>
      </aside>
      <main class="main-area">
        <header class="topbar">
          <div class="breadcrumb"><span>Workspace</span><span class="breadcrumb-separator">/</span><strong>Printer monitoring</strong></div>
          <div class="topbar-status"><span class="online-pulse"></span> System operational</div>
        </header>
        <div class="page-content"><router-outlet /></div>
      </main>
    </div>
  `,
})
export class App {}
