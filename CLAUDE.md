# Workout Tracker

App web responsivo para montar treinos, registrar execuções e cardio e acompanhar evolução. Multiusuário, com dados isolados por conta. Responda em português do Brasil.

## Estado atual

- Frontend (`FrontEnd/`) e backend (`BackEnd/`) estão **integrados por API**. Mocks em `data-access/mocks` servem só para testes.
- Trechos da documentação que tratam o backend como futuro ou mandam usar só mocks estão **desatualizados**, inclusive em `.github/copilot-instructions.md` e `Docs/Arquitetura/arquitetura.md`. Em caso de conflito, vale o código e depois o documento da funcionalidade.

## Rodar localmente

Na raiz, em dois terminais, com a API primeiro:

```sh
dotnet run --project BackEnd/src/WorkoutTracker.Api/WorkoutTracker.Api.csproj   # http://localhost:5225 (/swagger, /health)
npm --prefix FrontEnd start                                                     # http://localhost:4200 (proxy de /api)
```

Configurações e segredos ficam nos User Secrets da API; veja `BackEnd/README.md`.

## Validar alterações

```sh
npm --prefix FrontEnd test -- --watch=false
npm --prefix FrontEnd run build
dotnet build BackEnd/WorkoutTracker.sln
dotnet test BackEnd/WorkoutTracker.sln
```

Os testes de Infrastructure e parte dos de API usam Testcontainers e precisam de Docker. Sem Docker, rode os projetos Domain.Tests e Application.Tests e informe o que não foi executado.

## Banco de dados: cuidado

- O ambiente local pode apontar para o **mesmo PostgreSQL da homologação** (MonsterASP), com contas reais. Considere que qualquer gravação local aparece no site.
- Não aplique migrations, scripts ou alterações de dados nesse banco sem autorização explícita para aquela ação.
- O servidor reaproveita conexões entre clientes: **nunca use `SET` de sessão** (por exemplo, `default_transaction_read_only`), pois ele vaza para o app. Para consultas somente leitura, use `BEGIN READ ONLY`.
- Mudança de schema é feita por migration do EF Core, nunca por `EnsureCreated` ou SQL manual.

## Homologação

- Site: https://web-workouttracker.runasp.net
- API: https://workouttracker.runasp.net
- `Authentication__AllowUnverifiedEmail=true` está ativo porque não há provedor de e-mail. Desligado, contas não confirmadas recebem "Credenciais inválidas" mesmo com a senha certa.

## Onde fica cada coisa

**Frontend:** Angular 21, componentes standalone, signals, Reactive Forms e SCSS.
- `src/app/features/<funcionalidade>/`: telas e o respectivo serviço de dados (`*.service.ts`)
- `src/app/core/auth/`: sessão, guard e interceptor
- `src/app/data-access/`: modelos, mensagens de erro e `OwnedApiCollection`, base para coleções da API
- `src/app/layout/`: layout principal e menu lateral
- Rotas em `src/app/app.routes.ts`, com lazy loading

**Backend:** .NET 10, Clean Architecture (Api → Application → Domain; Infrastructure implementa os contratos).
- Controllers finos; casos de uso e contratos em `Application/Features/<Funcionalidade>/`
- Repositórios, DbContext e migrations em `Infrastructure/Persistence/`
- Sem MediatR, microsserviços ou bibliotecas novas sem necessidade justificada

## Regras que não podem quebrar

- O dono dos dados vem da sessão autenticada, nunca de um ID enviado pelo frontend. Recurso de outro usuário retorna `404`.
- Grupos musculares e exercícios podem ser **padrão** (compartilhados, sem edição pelo usuário) ou pessoais.
- Iniciar um treino cria um **snapshot**: editar o cadastro não altera execuções nem histórico.
- Só **Começar Treino** inicia e só **Finalizar Treino** conclui. Cada série é persistida ao salvar, mas só entra no histórico após a finalização.
- Cadastros são inativados, não excluídos fisicamente.
- O usuário pode excluir do histórico, em definitivo, treinos e cardios **finalizados**. Sem outra conclusão no ciclo atual, o treino volta a pendente.
- **Iniciar próximo ciclo** soma 1 e exige todos os treinos ativos concluídos. **Resetar ciclo** volta ao Ciclo 1 e marca as execuções anteriores do grupo com `CycleNumber = 0` (fora da contagem). Nenhum dos dois apaga histórico ou calendário, nem é permitido com treino em andamento.

## Documentação por assunto

Leia só o que for pertinente à tarefa:

| Assunto | Documento |
|---|---|
| Regras de cada funcionalidade | `Docs/Funcionalidades/` |
| Telas e fluxo | `Docs/Design/navegacao.md`, `Docs/Design/identidade-visual.md` |
| Arquitetura do backend | `Docs/Arquitetura/arquitetura-backend.md` |
| Endpoints, configuração e migrations | `BackEnd/README.md` |

## Forma de trabalho

- Implemente só o que foi pedido. Se faltar uma regra de negócio, pergunte em vez de inventar.
- Reutilize componentes e estilos existentes e mantenha desktop, tablet e celular funcionando.
- Ao mudar uma regra ou comportamento, atualize o documento correspondente em `Docs/`.
- Nunca grave senhas, chaves ou connection strings em arquivos versionados.
- Não faça commit nem push sem pedido.
