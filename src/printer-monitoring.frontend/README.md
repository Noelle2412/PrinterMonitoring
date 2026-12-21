# Printer monitoring frontend

An Angular dashboard for the PrinterMonitoring backend. It lists printer snapshots, refreshes fleet data every 10 seconds, and provides a per-printer overview with live sensor readings and start, stop, pause, reset, and resume controls.

## Development server

Start the backend on `http://localhost:5299`, then run the frontend:

```bash
npm start
```

Open `http://localhost:4200/`. The Angular development server proxies `/api` requests to the backend at `http://localhost:5299`. The production frontend expects `/api` to be routed to the backend by the hosting environment.

## Code scaffolding

Angular CLI includes powerful code scaffolding tools. To generate a new component, run:

```bash
ng generate component component-name
```

For a complete list of available schematics (such as `components`, `directives`, or `pipes`), run:

```bash
ng generate --help
```

## Building

To build the project run:

```bash
ng build
```

This will compile your project and store the build artifacts in the `dist/` directory. By default, the production build optimizes your application for performance and speed.

## Running unit tests

To execute unit tests with the [Vitest](https://vitest.dev/) test runner, use the following command:

```bash
ng test
```

## Running end-to-end tests

For end-to-end (e2e) testing, run:

```bash
ng e2e
```

Angular CLI does not come with an end-to-end testing framework by default. You can choose one that suits your needs.

## Additional Resources

For more information on using the Angular CLI, including detailed command references, visit the [Angular CLI Overview and Command Reference](https://angular.dev/tools/cli) page.
