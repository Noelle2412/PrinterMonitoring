import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, OnDestroy, OnInit, inject, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { Subscription, timer } from 'rxjs';
import {
  getErrorMessage,
  percentage,
  PrinterCommand,
  PrinterService,
  PrinterSnapshot,
  printerStatus,
  printerStatusClass,
} from './printer.service';

@Component({
  selector: 'app-printer-detail',
  imports: [DatePipe, DecimalPipe, RouterLink],
  template: `
    <a class="back-link" routerLink="/">&#8592; Back to all printers</a>

    @if (error() && !printer()) {
      <div class="notice notice-error" role="alert"><strong>Unable to load this printer.</strong> {{ error() }}</div>
      <button class="button button-secondary" type="button" (click)="refresh()">Try again</button>
    } @else if (printer(); as current) {
      <section class="detail-heading">
        <div class="detail-title-group">
          <div class="detail-avatar" aria-hidden="true">&#9635;</div>
          <div>
            <p class="eyebrow">PRINTER OVERVIEW</p>
            <h1>{{ current.printerId }}</h1>
            <p class="heading-copy">{{ current.manufacturer }} {{ current.model }}</p>
          </div>
        </div>
        <span class="status-pill status-large" [class]="'status-pill status-large ' + statusClass(current)"><i></i>{{ status(current) }}</span>
      </section>

      @if (current.hasError && current.errorMessage) {
        <div class="notice notice-error" role="alert"><strong>Printer reported an error:</strong> {{ current.errorMessage }}</div>
      }
      @if (error()) {
        <div class="notice notice-error" role="alert">The latest refresh failed: {{ error() }}</div>
      }
      @if (commandMessage()) {
        <div class="notice notice-success" role="status">{{ commandMessage() }}</div>
      }

      <section class="panel control-panel">
        <div class="panel-heading">
          <div><h2>Printer controls</h2><p>Send an action to this printer</p></div>
          @if (commandBusy()) { <span class="command-progress"><span class="loading-spinner"></span> Sending command…</span> }
        </div>
        <div class="control-actions">
          <button class="button button-primary" type="button" (click)="send('start')" [disabled]="commandBusy() || !current.isOnline"><span aria-hidden="true">&#9654;</span> Start</button>
          <button class="button button-secondary" type="button" (click)="send('pause')" [disabled]="commandBusy() || !current.isOnline"><span aria-hidden="true">&#10074;&#10074;</span> Pause</button>
          <button class="button button-secondary" type="button" (click)="send('resume')" [disabled]="commandBusy() || !current.isOnline"><span aria-hidden="true">&#9654;</span> Resume</button>
          <button class="button button-secondary" type="button" (click)="send('stop')" [disabled]="commandBusy() || !current.isOnline"><span aria-hidden="true">&#9632;</span> Stop</button>
          <button class="button button-danger" type="button" (click)="send('reset')" [disabled]="commandBusy() || !current.isOnline"><span aria-hidden="true">&#8635;</span> Reset</button>
        </div>
        @if (!current.isOnline) { <p class="control-hint">Controls are unavailable while this printer is offline.</p> }
        @if (commandError()) { <p class="command-error" role="alert">{{ commandError() }}</p> }
      </section>

      <div class="detail-grid">
        <section class="panel detail-card job-card">
          <div class="panel-heading"><div><h2>Production</h2><p>Current job performance</p></div><span class="detail-symbol" aria-hidden="true">&#8644;</span></div>
          <div class="job-summary"><div><span class="data-label">CURRENT JOB</span><strong>{{ current.currentJob || 'No active job' }}</strong></div><span class="job-percent">{{ progress(current.progress) }}%</span></div>
          <div class="progress-track progress-track-large"><span [style.width.%]="progress(current.progress)"></span></div>
          <div class="production-metrics">
            <div><span class="data-label">COMPLETED</span><strong>{{ current.printedItems | number }}</strong><small>items</small></div>
            <div><span class="data-label">TARGET</span><strong>{{ current.targetItems | number }}</strong><small>items</small></div>
            <div><span class="data-label">JOB PROGRESS</span><strong>{{ progress(current.progress) }}<small>%</small></strong></div>
          </div>
        </section>

        <section class="panel detail-card">
          <div class="panel-heading"><div><h2>Environment</h2><p>Live sensor readings</p></div><span class="detail-symbol detail-symbol-amber" aria-hidden="true">&#9681;</span></div>
          <div class="sensor-row"><div class="sensor-icon temperature-icon" aria-hidden="true">&#176;</div><div class="sensor-info"><span class="data-label">TEMPERATURE</span><strong>{{ current.temperature | number:'1.0-1' }} <small>°C</small></strong></div><span class="sensor-note">Printer</span></div>
          <div class="sensor-row"><div class="sensor-icon paper-icon" aria-hidden="true">&#9638;</div><div class="sensor-info"><span class="data-label">PAPER LEVEL</span><strong>{{ progress(current.paperLevel) }}<small>%</small></strong></div><div class="mini-level"><span [style.width.%]="progress(current.paperLevel)"></span></div></div>
        </section>

        <section class="panel detail-card ink-card">
          <div class="panel-heading"><div><h2>Ink levels</h2><p>Remaining supply by color</p></div><span class="detail-symbol detail-symbol-violet" aria-hidden="true">&#9679;</span></div>
          @if (inkEntries(current).length) {
            <div class="ink-list">
              @for (ink of inkEntries(current); track ink[0]) {
                <div class="ink-row"><div class="ink-name"><span class="ink-dot" [class]="'ink-dot ink-' + ink[0].toLowerCase()"></span><span>{{ ink[0] }}</span><strong>{{ progress(ink[1]) }}%</strong></div><div class="progress-track ink-track"><span [style.width.%]="progress(ink[1])" [class]="'ink-fill ink-' + ink[0].toLowerCase()"></span></div></div>
              }
            </div>
          } @else { <p class="muted-copy">No ink level data reported.</p> }
        </section>

        <section class="panel detail-card device-card">
          <div class="panel-heading"><div><h2>Device information</h2><p>Connection and update details</p></div></div>
          <dl class="device-list">
            <div><dt>Manufacturer</dt><dd>{{ current.manufacturer || '—' }}</dd></div>
            <div><dt>Model</dt><dd>{{ current.model || '—' }}</dd></div>
            <div><dt>Connection</dt><dd><span class="connection-dot" [class.connection-offline]="!current.isOnline"></span>{{ current.isOnline ? 'Connected' : 'Offline' }}</dd></div>
            <div><dt>Last updated</dt><dd>{{ current.lastUpdatedUtc | date:'medium' }}</dd></div>
          </dl>
        </section>
      </div>
    } @else {
      <div class="empty-state detail-loading"><span class="loading-spinner"></span><p>Loading printer details…</p></div>
    }
  `,
})
export class PrinterDetail implements OnInit, OnDestroy {
  private readonly route = inject(ActivatedRoute);
  private readonly api = inject(PrinterService);
  private printerId = '';
  private pollSubscription?: Subscription;
  private routeSubscription?: Subscription;
  private commandSubscription?: Subscription;

  readonly printer = signal<PrinterSnapshot | null>(null);
  readonly error = signal<string | null>(null);
  readonly commandError = signal<string | null>(null);
  readonly commandMessage = signal<string | null>(null);
  readonly commandBusy = signal(false);

  ngOnInit(): void {
    this.routeSubscription = this.route.paramMap.subscribe((params) => {
      this.printerId = params.get('printerId') ?? '';
      this.pollSubscription?.unsubscribe();
      if (!this.printerId) {
        this.error.set('A printer identifier was not provided.');
        return;
      }
      this.pollSubscription = timer(0, 5_000).subscribe(() => this.refresh());
    });
  }

  ngOnDestroy(): void {
    this.pollSubscription?.unsubscribe();
    this.routeSubscription?.unsubscribe();
    this.commandSubscription?.unsubscribe();
  }

  refresh(): void {
    if (!this.printerId) return;
    this.api.getPrinter(this.printerId).subscribe({
      next: (printer) => {
        this.printer.set(printer);
        this.error.set(null);
      },
      error: (error: unknown) => this.error.set(getErrorMessage(error)),
    });
  }

  send(command: PrinterCommand): void {
    if (this.commandBusy() || !this.printerId) return;
    this.commandBusy.set(true);
    this.commandError.set(null);
    this.commandMessage.set(null);
    this.commandSubscription = this.api.sendCommand(this.printerId, command).subscribe({
      next: () => {
        this.commandBusy.set(false);
        this.commandMessage.set(`${command[0].toUpperCase()}${command.slice(1)} command sent successfully.`);
        this.refresh();
      },
      error: (error: unknown) => {
        this.commandBusy.set(false);
        this.commandError.set(getErrorMessage(error));
      },
    });
  }

  status = printerStatus;
  statusClass = printerStatusClass;
  progress = percentage;
  inkEntries(printer: PrinterSnapshot): [string, number][] {
    return Object.entries(printer.inkLevels ?? {});
  }
}
