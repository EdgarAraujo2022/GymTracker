# WorkoutTracker

This project was generated using [Angular CLI](https://github.com/angular/angular-cli) version 21.2.31.

## Login simulado

Para testar, use `teste@workouttracker.local` e qualquer senha não vazia. Outros e-mails retornam credenciais inválidas. A sessão existe apenas em memória e é perdida ao recarregar a página. Este mock não fornece segurança e não deve ser usado com credenciais reais.

O cadastro também é simulado: os dados ficam em memória sem armazenar senhas, não há envio de e-mail e as contas criadas permanecem pendentes de confirmação, sem acesso ao sistema. Recuperação de senha, confirmação de e-mail e login social ainda não estão implementados.

Neste ambiente, a instalação com npm 10.9.4 exigiu `npm install --legacy-peer-deps` devido a um erro na resolução de dependências.

## Development server

To start a local development server, run:

```bash
ng serve
```

Once the server is running, open your browser and navigate to `http://localhost:4200/`. The application will automatically reload whenever you modify any of the source files.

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
