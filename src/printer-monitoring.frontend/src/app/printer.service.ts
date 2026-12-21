import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Injectable, signal } from '@angular/core';
import { Observable } from 'rxjs';

export interface PrinterSnapshot {
  printerId: string;
  manufacturer: string;
  model: string;
  state: number;
  isOnline: boolean;
  hasError: boolean;
  errorMessage: string;
  currentJob: string;
  progress: number;
  printedItems: number;
  targetItems: number;
  temperature: number;
  paperLevel: number;
  inkLevels: Record<string, number>;
  lastUpdatedUtc: string;
}

export type PrinterCommand = 'start' | 'stop' | 'pause' | 'reset' | 'resume';

@Injectable({ providedIn: 'root' })
export class PrinterService {
  private readonly apiUrl = '/api/printers';
  private readonly http: HttpClient;

  readonly printers = signal<PrinterSnapshot[]>([]);
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);

  constructor(http: HttpClient) {
    this.http = http;
  }

  refreshPrinters(): void {
    this.http.get<Record<string, PrinterSnapshot>>(this.apiUrl).subscribe({
      next: (printers) => {
        this.printers.set(Object.values(printers));
        this.loading.set(false);
        this.error.set(null);
      },
      error: (error: unknown) => {
        this.loading.set(false);
        this.error.set(getErrorMessage(error));
      },
    });
  }

  getPrinter(printerId: string): Observable<PrinterSnapshot> {
    return this.http.get<PrinterSnapshot>(`${this.apiUrl}/${encodeURIComponent(printerId)}`);
  }

  sendCommand(printerId: string, command: PrinterCommand): Observable<void> {
    return this.http.post<void>(`${this.apiUrl}/${encodeURIComponent(printerId)}/${command}`, null);
  }
}

export function getErrorMessage(error: unknown): string {
  if (error instanceof HttpErrorResponse) {
    if (typeof error.error === 'string' && error.error.trim()) {
      return error.error;
    }

    return error.message || `Request failed with status ${error.status}.`;
  }

  return error instanceof Error ? error.message : 'An unexpected error occurred.';
}

export function printerStatus(printer: PrinterSnapshot): string {
  if (!printer.isOnline) return 'Offline';
  if (printer.hasError || printer.state === 4) return 'Error';

  return ['Offline', 'Idle', 'Printing', 'Paused', 'Error'][printer.state] ?? 'Unknown';
}

export function printerStatusClass(printer: PrinterSnapshot): string {
  return printerStatus(printer).toLowerCase();
}

export function percentage(value: number): number {
  return Math.max(0, Math.min(100, Math.round(value)));
}
