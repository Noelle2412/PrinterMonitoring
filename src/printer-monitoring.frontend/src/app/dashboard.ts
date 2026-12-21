import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, OnDestroy, OnInit, computed, inject } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { Subscription, timer } from 'rxjs';
import { percentage, PrinterService, printerStatus, printerStatusClass } from './printer.service';
import type { PrinterSnapshot } from './printer.service';

@Component({
  selector: 'app-dashboard',
  imports: [DatePipe, DecimalPipe, RouterLink],
  template: `
    <section class="page-heading">
      <div>
        <p class="eyebrow">FLEET OVERVIEW</p>
        <h1>Printers</h1>
        <p class="heading-copy">Monitor your connected printers and production at a glance.</p>
      </div>
      <button class="button button-secondary refresh-button" type="button" (click)="refresh()">
        <span aria-hidden="true">&#8635;</span> Refresh
      </button>
    </section>

    @if (api.error()) {
      <div class="notice notice-error" role="alert">
        <strong>Could not load printer data.</strong> {{ api.error() }}
        <button class="notice-action" type="button" (click)="refresh()">Try again</button>
      </div>
    }

    <section class="stats-grid" aria-label="Fleet summary">
      <article class="stat-card">
        <div class="stat-icon stat-icon-blue" aria-hidden="true">&#9635;</div>
        <div><p>Total printers</p><strong>{{ api.printers().length }}</strong></div>
        <span class="stat-caption">In your fleet</span>
      </article>
      <article class="stat-card">
        <div class="stat-icon stat-icon-green" aria-hidden="true">&#9679;</div>
        <div><p>Online</p><strong>{{ onlineCount() }}</strong></div>
        <span class="stat-caption">Connected now</span>
      </article>
      <article class="stat-card">
        <div class="stat-icon stat-icon-amber" aria-hidden="true">&#9888;</div>
        <div><p>Needs attention</p><strong>{{ attentionCount() }}</strong></div>
        <span class="stat-caption">Offline or in error</span>
      </article>
      <article class="stat-card">
        <div class="stat-icon stat-icon-violet" aria-hidden="true">&#8644;</div>
        <div><p>Active jobs</p><strong>{{ activeJobsCount() }}</strong></div>
        <span class="stat-caption">Printing right now</span>
      </article>
    </section>

    <section class="panel printer-panel">
      <div class="panel-heading">
        <div>
          <h2>All printers</h2>
          <p>Live status and production details</p>
        </div>
        <span class="live-indicator"><span></span> LIVE</span>
      </div>

      @if (api.loading() && !api.printers().length) {
        <div class="empty-state"><span class="loading-spinner"></span><p>Connecting to printer fleet…</p></div>
      } @else if (!api.printers().length && !api.error()) {
        <div class="empty-state">
          <div class="empty-icon" aria-hidden="true">&#9635;</div>
          <h3>No printers found</h3>
          <p>Printer information will appear here when the backend connects to a printer.</p>
          <button class="button button-secondary" type="button" (click)="refresh()">Refresh data</button>
        </div>
      } @else if (api.printers().length) {
        <div class="table-scroll">
          <table class="printer-table">
            <thead><tr>
              <th>PRINTER</th><th>STATUS</th><th>CURRENT JOB</th><th>PROGRESS</th><th>OUTPUT</th><th>TEMPERATURE</th><th>SUPPLIES</th><th>UPDATED</th><th></th>
            </tr></thead>
            <tbody>
              @for (printer of api.printers(); track printer.printerId) {
                <tr class="printer-row" [routerLink]="['/printers', printer.printerId]" tabindex="0" (keydown.enter)="openPrinter(printer.printerId)">
                  <td>
                    <div class="printer-cell">
                      <div class="printer-avatar" aria-hidden="true">&#9635;</div>
                      <div><strong>{{ printer.printerId }}</strong><span>{{ printer.manufacturer }} {{ printer.model }}</span></div>
                    </div>
                  </td>
                  <td>
                    <span class="status-pill" [class]="'status-pill ' + statusClass(printer)"><i></i>{{ status(printer) }}</span>
                    @if (printer.hasError && printer.errorMessage) { <span class="table-error">{{ printer.errorMessage }}</span> }
                  </td>
                  <td><span class="job-name">{{ printer.currentJob || '—' }}</span></td>
                  <td>
                    <div class="progress-cell"><div class="progress-track"><span [style.width.%]="progress(printer.progress)"></span></div><small>{{ progress(printer.progress) }}%</small></div>
                  </td>
                  <td><span class="output-value">{{ printer.printedItems }}<span> / {{ printer.targetItems }}</span></span></td>
                  <td><span class="temperature-value">{{ printer.temperature | number:'1.0-1' }}<small> °C</small></span></td>
                  <td><span class="supplies-value">Paper {{ progress(printer.paperLevel) }}%<small>{{ inkSummary(printer) }}</small></span></td>
                  <td><span class="updated-value">{{ printer.lastUpdatedUtc | date:'short' }}</span></td>
                  <td><span class="row-arrow" aria-hidden="true">&#8594;</span></td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      }
      <div class="panel-footer"><span>Updates automatically every 10 seconds</span><span>{{ onlineCount() }} of {{ api.printers().length }} online</span></div>
    </section>
  `,
})
export class Dashboard implements OnInit, OnDestroy {
  readonly api = inject(PrinterService);
  private readonly router = inject(Router);
  readonly onlineCount = computed(() => this.api.printers().filter((printer) => printer.isOnline).length);
  readonly attentionCount = computed(() => this.api.printers().filter((printer) => !printer.isOnline || printer.hasError).length);
  readonly activeJobsCount = computed(() => this.api.printers().filter((printer) => printer.isOnline && printer.state === 2).length);
  private pollSubscription?: Subscription;

  ngOnInit(): void {
    this.pollSubscription = timer(0, 10_000).subscribe(() => this.api.refreshPrinters());
  }

  ngOnDestroy(): void {
    this.pollSubscription?.unsubscribe();
  }

  refresh(): void {
    this.api.refreshPrinters();
  }

  openPrinter(printerId: string): void {
    void this.router.navigate(['/printers', printerId]);
  }

  status = printerStatus;
  statusClass = printerStatusClass;
  progress = percentage;

  inkSummary(printer: PrinterSnapshot): string {
    const levels = Object.entries(printer.inkLevels ?? {})
      .map(([name, value]) => `${name} ${percentage(value)}%`)
      .join(' · ');
    return levels || 'No ink data';
  }
}
