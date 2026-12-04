# Workout Tracker Backend

API REST em ASP.NET Core .NET 10, organizada em Clean Architecture e usando PostgreSQL, EF Core, ASP.NET Core Identity e JWT.

## Estrutura

```text
src/
  WorkoutTracker.Api/             Controllers, middlewares e composição
  WorkoutTracker.Application/     Casos de uso e contratos internos
  WorkoutTracker.Domain/          Regras e entidades do domínio
  WorkoutTracker.Infrastructure/  Identity, EF Core, PostgreSQL e tokens
tests/
  WorkoutTracker.Domain.Tests/
  WorkoutTracker.Application.Tests/
  WorkoutTracker.Infrastructure.Tests/
  WorkoutTracker.Api.Tests/
```

Dependências entre camadas: Domain não depende de projetos da solução; Application depende de Domain; Infrastructure implementa contratos da Application; API compõe Application e Infrastructure.

## Requisitos locais

- .NET SDK 10.
- PostgreSQL acessível em `localhost:5432` com o database `workout_tracker` criado.
- Docker disponível para os testes PostgreSQL isolados.

O ambiente local atual utiliza o container PostgreSQL `AuthDb`. A senha deve permanecer no ambiente ou no User Secrets, nunca em arquivos versionados.

## User Secrets

Execute os comandos na raiz do workspace:

```sh
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=workout_tracker;Username=admin;Password=<senha-local>;SSL Mode=Disable" --project BackEnd/src/WorkoutTracker.Api/WorkoutTracker.Api.csproj
dotnet user-secrets set "Jwt:SigningKey" "$(openssl rand -base64 32)" --project BackEnd/src/WorkoutTracker.Api/WorkoutTracker.Api.csproj
dotnet user-secrets set "Legal:TermsVersion" "<versao-publicada-dos-termos>" --project BackEnd/src/WorkoutTracker.Api/WorkoutTracker.Api.csproj
dotnet user-secrets set "Legal:PrivacyPolicyVersion" "<versao-publicada-da-politica>" --project BackEnd/src/WorkoutTracker.Api/WorkoutTracker.Api.csproj
```

Issuer `WorkoutTracker.Api`, audience `WorkoutTracker.Angular` e expiração de access token de 15 minutos estão em `appsettings.json`. A chave de assinatura deve ser Base64 com ao menos 256 bits. O cadastro retorna `503` até as duas versões legais estarem configuradas e o envio de e-mail estar disponível.

As minutas em `Docs/Legal/` usam `draft-1`. Esse identificador está configurado apenas nos User Secrets locais para permitir testes de desenvolvimento; não representa aprovação jurídica e não deve ser usado em homologação ou produção. Configure ali os identificadores publicados depois da revisão.

Em Development, e-mails são armazenados apenas em memória e podem ser inspecionados em `GET /api/dev/emails`. Esse endpoint e os tokens contidos nas mensagens não existem em outros ambientes. Homologação e produção precisam configurar um provedor de e-mail e armazenamento persistente/compartilhado de chaves ASP.NET Data Protection; esses serviços ainda não foram escolhidos.

## Banco e migrations

Com o PostgreSQL ativo e o database criado:

```sh
dotnet ef database update --project BackEnd/src/WorkoutTracker.Infrastructure/WorkoutTracker.Infrastructure.csproj --startup-project BackEnd/src/WorkoutTracker.Api/WorkoutTracker.Api.csproj
```

Para criar uma migration:

```sh
dotnet ef migrations add <NomeDaMigration> --project BackEnd/src/WorkoutTracker.Infrastructure/WorkoutTracker.Infrastructure.csproj --startup-project BackEnd/src/WorkoutTracker.Api/WorkoutTracker.Api.csproj --output-dir Persistence/Migrations
```

Não use `EnsureCreated`; a evolução do schema ocorre por migrations.

## Executar e testar

```sh
dotnet run --project BackEnd/src/WorkoutTracker.Api/WorkoutTracker.Api.csproj
npm --prefix FrontEnd start -- --host 127.0.0.1 --port 4200
npm --prefix FrontEnd test -- --watch=false
dotnet test BackEnd/WorkoutTracker.sln
```

Swagger: `/swagger`. Health check: `/health`. O CORS de Development permite `http://localhost:4200`.

O `npm start` do frontend utiliza `FrontEnd/proxy.conf.json` para encaminhar `/api` a `http://localhost:5225`. Isso mantém as chamadas e o cookie de refresh na origem do frontend durante o desenvolvimento. Inicie o backend antes do frontend.

Os testes de Infrastructure e de integração HTTP de grupos musculares, exercícios e treinos criam PostgreSQL efêmero por meio de Testcontainers e não utilizam o banco de desenvolvimento.

## Endpoints

| Método | Endpoint | Acesso | Resultado principal |
|---|---|---|---|
| GET | `/api/auth/registration-policy` | Público | Versões legais exigidas para cadastro; `503` se não configuradas |
| POST | `/api/auth/register` | Público | `201`; recebe `name`, `email`, `password`, `termsAccepted`, `termsVersion`, `privacyPolicyVersion`; duplicidade `409` |
| POST | `/api/auth/email-confirmation` | Público | `202`; recebe `email`, resposta não revela existência da conta |
| POST | `/api/auth/email-confirmation/resend` | Público | `202`; reenvio com resposta genérica |
| POST | `/api/auth/email-confirmation/confirm` | Público | `204`; recebe `userId` (`Guid`) e `token`; inválido/expirado/usado `400` |
| POST | `/api/auth/login` | Público | `200` com `accessToken`, expiração e perfil; refresh token em cookie HttpOnly; falha `401` genérica |
| POST | `/api/auth/refresh` | Cookie + Origin permitido | `200`, rotaciona cookie e access token; sessão inválida `401` |
| POST | `/api/auth/logout` | Cookie + Origin permitido | `204`; revoga a sessão e remove o cookie |
| POST | `/api/auth/password/forgot` | Público | `202` genérico; recebe `email` |
| POST | `/api/auth/password/reset` | Público | `204`; recebe `email`, `token`, `newPassword`; token inválido `400` |
| GET | `/api/users/me` | Bearer | `200` com perfil do usuário nas claims |
| PUT | `/api/users/me` | Bearer | Atualiza `name`; não aceita identificador de usuário |
| PUT | `/api/users/me/password` | Bearer | Recebe `currentPassword` e `newPassword`; revoga outras sessões |
| GET | `/api/workout-groups` | Bearer | Lista os grupos do usuário, incluindo ativos e inativos |
| GET | `/api/workout-groups/{id}` | Bearer | Consulta grupo próprio; inexistente ou de outro usuário `404` |
| POST | `/api/workout-groups` | Bearer | Cria grupo ativo com `name` e `description` opcional; `201` com Location |
| PUT | `/api/workout-groups/{id}` | Bearer | Altera `name` e `description`; não altera proprietário ou status |
| PUT | `/api/workout-groups/{id}/active` | Bearer | Recebe `isActive` para ativar ou inativar |
| PUT | `/api/workout-groups/{id}/current` | Bearer | Seleciona grupo ativo como atual; grupo inativo `409` |
| GET | `/api/muscle-groups` | Bearer | Lista grupos ativos; `?includeInactive=true` inclui inativos |
| GET | `/api/muscle-groups/{id}` | Bearer | Consulta grupo próprio, inclusive inativo; inexistente ou de outro usuário `404` |
| POST | `/api/muscle-groups` | Bearer | Cria grupo ativo com `name` e `description` opcional; `201` com Location |
| PUT | `/api/muscle-groups/{id}` | Bearer | Altera `name` e `description` sem alterar proprietário ou status |
| PUT | `/api/muscle-groups/{id}/active` | Bearer | Recebe `isActive` para ativar ou inativar |
| GET | `/api/exercises` | Bearer | Lista exercícios ativos; `?includeInactive=true` inclui inativos |
| GET | `/api/exercises/{id}` | Bearer | Consulta exercício próprio, inclusive inativo; inexistente ou de outro usuário `404` |
| POST | `/api/exercises` | Bearer | Cria exercício ativo com `muscleGroupId`, `name` e `description` opcional; `201` com Location |
| PUT | `/api/exercises/{id}` | Bearer | Altera grupo muscular, nome e descrição, sem alterar status |
| PUT | `/api/exercises/{id}/active` | Bearer | Recebe `isActive` para ativar ou inativar |
| POST | `/api/workouts` | Bearer | Cria treino e associa exercícios ativos do proprietário do grupo; `201` com Location |
| GET | `/api/workouts?workoutGroupId={id}` | Bearer | Lista treinos ativos próprios, na ordem configurada; `includeInactive=true` inclui inativos |
| GET | `/api/workouts/{id}` | Bearer | Consulta treino próprio; inexistente ou de outro usuário `404` |
| GET | `/api/workouts/{id}/active-execution` | Bearer | Snapshot da execução ativa, inclusive de treino inativo; sem execução `204`; treino alheio/inexistente `404` |
| GET | `/api/exercises/{id}/history` | Bearer | Séries de execuções concluídas do exercício próprio, da mais recente à mais antiga |
| PUT | `/api/workouts/{id}` | Bearer | Altera `name`, `description` e `order`, preservando o grupo original |
| PUT | `/api/workouts/{id}/active` | Bearer | Recebe `isActive` para ativar ou inativar logicamente |
| POST | `/api/workouts/{id}/exercises` | Bearer | Inclui exercício ativo próprio com prescrição; `201` e Location do treino atualizado |
| PUT | `/api/workouts/{id}/exercises/{workoutExerciseId}` | Bearer | Altera ordem, séries, repetições, descanso e observação da associação |
| DELETE | `/api/workouts/{id}/exercises/{workoutExerciseId}` | Bearer | Remove logicamente a associação, preservando catálogo e histórico; `204` |
| GET | `/api/home?month={m}&year={a}` | Bearer | Retorna grupo atual, até cinco treinos da sequência do ciclo e execuções concluídas do mês UTC |
| POST | `/api/home/workout-groups/{id}/cycle/reset` | Bearer | Reinicia ciclo apenas após conclusão de todos os treinos ativos e sem execução em andamento |
| POST | `/api/workout-executions` | Bearer | Inicia execução de treino próprio; outra execução ativa do mesmo treino `409` |
| GET | `/api/workout-executions/{id}` | Bearer | Consulta execução própria, snapshot planejado e séries realizadas |
| PUT | `/api/workout-executions/{id}/exercises/{executionExerciseId}/sets/{number}` | Bearer | Registra ou atualiza a série; execução finalizada `409` |
| POST | `/api/workout-executions/{id}/finish` | Bearer | Finaliza execução; segunda finalização `409` |

Erros usam `ProblemDetails`/`ValidationProblemDetails`. Endpoints de autenticação têm limitação de requisições. Refresh e logout exigem origem configurada para proteger o cookie contra CSRF.

Grupos usam ID inteiro gerado pelo banco e proprietário `Guid` obtido exclusivamente do token. O nome é obrigatório (até 100 caracteres), a descrição é opcional (até 500), e nomes repetidos são permitidos. O primeiro grupo cadastrado é selecionado automaticamente; inativar o atual remove a seleção, e reativá-lo não o seleciona novamente. `isCurrent` é retornado em consultas e alterações. As alterações são serializadas por usuário em transação e um índice único parcial impede mais de um grupo atual. Não há exclusão física. O endpoint de grupos ainda não inclui contagem de treinos; a Home retorna a quantidade do grupo atual.

Grupos musculares também usam ID inteiro e proprietário `Guid` da autenticação. O nome é obrigatório (até 100 caracteres), a descrição é opcional (até 500), e nomes repetidos são permitidos. Novos grupos são ativos; inativos podem ser consultados por ID ou com `includeInactive=true` e reativados. Não há exclusão física.

Exercícios pertencem ao proprietário do grupo muscular associado, sem campo de usuário duplicado. A associação no cadastro e na edição exige grupo ativo próprio; grupos inexistentes ou de outro usuário retornam `404` e grupos próprios inativos retornam `409`. A validação e a gravação são feitas sob bloqueio transacional do grupo para evitar associação simultânea à inativação. Exercícios existentes permanecem consultáveis quando o grupo é inativado; seu status pode ser alterado, mas editar os demais campos exige grupo ativo, conforme o comportamento do frontend. Nome é obrigatório (até 100 caracteres), descrição opcional (até 500), nomes repetidos são permitidos, e não há exclusão física.

Treinos são vinculados a um grupo de treino, sem duplicar `UserId`. A criação exige ao menos um exercício ativo pertencente ao usuário, com ordem única e configurações planejadas. A manutenção permite editar nome, descrição e ordem, ativar/inativar e incluir, configurar ou remover exercícios. O grupo original é preservado. Treinos inativos são omitidos da listagem padrão, mas podem ser consultados por ID ou com `includeInactive=true`.

A remoção de associações utiliza `IsRemoved`, sem apagar o exercício do catálogo ou o registro original. Índices únicos parciais consideram apenas a composição vigente, permitindo reinclusão do exercício e reutilização da ordem; duplicidades vigentes retornam `409`. Alterar uma configuração para uma ordem ocupada também retorna `409`; use uma ordem livre intermediária ao trocar posições. Ordem e séries são positivas, descanso aceita zero, repetições têm até 20 caracteres e observação até 500. Um treino sem composição vigente não pode iniciar execução. Associações/exercícios de outro usuário retornam `404`; novas inclusões de exercícios inativos retornam `409`.

Execuções guardam cópias do nome do treino, grupo, nome/descrição/imagem do exercício e configurações planejadas no momento do início. Séries reais são persistidas à parte e podem exceder as séries planejadas; um `PUT` com o mesmo número de série atualiza o registro existente. Carga aceita zero ou valores positivos, repetições e número da série devem ser positivos, e observação tem até 500 caracteres. Séries e finalização são serializadas por lock da execução; inícios são serializados por lock do grupo e protegidos por índice único parcial por treino em execução. Execuções concluídas permanecem no calendário e não são apagadas ao reiniciar o ciclo.

Editar ou inativar treinos e remover associações não altera snapshots de execuções iniciadas ou concluídas, nem impede registrar/finalizar uma execução já iniciada. Alterações cadastrais e de composição compartilham o lock do grupo com o início de execuções. A inclusão bloqueia os registros do catálogo durante a validação de propriedade/status e gravação. A Home reflete nome, ordem e composição atuais, sem associações removidas; inativos não aparecem para novas execuções e o estado de conclusão do ciclo e o calendário são preservados.

O ciclo atual é mantido por grupo. O reinício incrementa o número do ciclo sem alterar o histórico e só é permitido quando todos os treinos ativos tiveram uma execução concluída no ciclo e não existe execução em andamento. É permitido repetir um treino concluído no mesmo dia; não é permitido manter duas execuções simultâneas do mesmo treino.

Datas são persistidas em UTC e respostas usam `DateTimeOffset`. O calendário filtra o mês solicitado por limites UTC; como não existe fuso horário configurável por usuário, a conversão para a data local do navegador permanece uma limitação a validar antes de integração.

Migrations: `AddWorkoutExecution` e incremental `AddWorkoutMaintenance`. A segunda adiciona `WorkoutExercises.IsRemoved` com valor inicial `false` e substitui os dois índices únicos por índices parciais, sem excluir dados. Aplique com o comando de `dotnet ef database update` acima. O rollback da segunda migration exige resolver previamente eventuais reinclusões que violem os índices antigos; não remove registros automaticamente. Exemplos completos de requests estão em `src/WorkoutTracker.Api/Workouts.http`.

Exemplo resumido da resposta da Home:

```json
{
  "currentWorkoutGroup": {
    "id": 1,
    "name": "Hipertrofia",
    "description": null,
    "workoutCount": 4,
    "cycleNumber": 1
  },
  "workoutSequence": [
    {
      "id": 12,
      "name": "Treino A",
      "order": 1,
      "exerciseCount": 5,
      "isCompleted": true,
      "latestCompletion": "2026-12-02T09:30:00+00:00",
      "isInProgress": false,
      "activeExecutionId": null
    }
  ],
  "calendar": [
    {
      "executionId": 27,
      "workoutName": "Treino A",
      "completedAt": "2026-12-02T09:30:00+00:00"
    }
  ],
  "canResetCycle": false
}
```

Uma resposta de `GET /api/workout-executions/{id}` contém `id`, `workoutId`, nomes de treino/grupo preservados, `startedAt`, `finishedAt`, `status` e `exercises`. Cada exercício contém seu snapshot de descrição/imagem e planejamento (`plannedSets`, `plannedRepetitions`, `plannedRestSeconds`, `plannedObservation`), além da lista `sets` com `number`, `load`, `repetitions`, `recordedAt` e `observation`.

### Imagens de grupos musculares e exercícios

Não há armazenamento de imagens no backend. `imageReference` é reservado nas tabelas e respostas, mas permanece `null`; enviar uma referência não nula no cadastro ou edição retorna `400`. Não há upload, remoção, substituição nem entrega de imagem padrão pelo backend nesta etapa. Não se deve interpretar `null` como confirmação de armazenamento. O frontend usa imagens padrão locais e desabilita a seleção e remoção de fotos.

Proposta para integração futura, ainda não implementada nem aprovada: uma interface de armazenamento que receba o usuário autenticado e um fluxo de imagem validado, devolva uma referência opaca e permita leitura e remoção autorizadas por proprietário, por exemplo:

```csharp
interface IImageStorage
{
    Task<string> SaveAsync(Guid ownerId, Stream content, string contentType, CancellationToken cancellationToken);
    Task<Stream> OpenReadAsync(Guid ownerId, string reference, CancellationToken cancellationToken);
    Task DeleteAsync(Guid ownerId, string reference, CancellationToken cancellationToken);
}
```

Antes de implementá-la, definir provedor, entrega da imagem padrão, autorização de leitura, coordenação de falhas entre banco e armazenamento e validação efetiva de JPEG/PNG de até 10 MB. Referências nunca devem ser aceitas como prova de propriedade.

## Integração Angular

O Angular usa a API para cadastro, login, restauração/renovação da sessão, logout, confirmação de e-mail e recuperação/redefinição de senha. O access token fica apenas em memória; o refresh token permanece no cookie HttpOnly. As versões legais são carregadas da API e o aceite/versionamento são enviados no cadastro.

Os cadastros, Home, detalhes, execução e histórico de séries usam APIs autenticadas. As listagens administrativas incluem inativos; falhas de carregamento e gravação são informadas na interface. Dados e status são operações separadas. A tela de Grupos de Treino consulta a contagem real e permite acessar `/grupos-treino/:groupId/treinos` para cadastrar, editar e montar a composição. A seleção atual, a sequência, as conclusões e o reinício de ciclo são persistidos pelo backend.

Execuções são retomadas pelo ID, preservando snapshots mesmo quando o treino é alterado ou inativado; séries só são confirmadas na tela após sucesso da API. O descanso visual é reconstruído a partir da última série persistida. O calendário usa dias/horários UTC explicitamente e permite abrir execuções concluídas em modo somente leitura. Não há fallback para mocks ou importação de dados demonstrativos antigos. Fixtures e gateways simulados remanescentes são exclusivos de testes.

As minutas servidas em `FrontEnd/public/legal/` devem ser mantidas sincronizadas com as fontes em `Docs/Legal/` até serem substituídas por textos aprovados.

No ambiente Development, consulte `GET /api/dev/emails` para abrir os links de confirmação e redefinição gerados pela caixa de saída em memória.

## Dependências principais

| Pacote | Versão |
|---|---:|
| `Microsoft.AspNetCore.Authentication.JwtBearer` | 10.0.15 |
| `Microsoft.AspNetCore.Identity.EntityFrameworkCore` | 10.0.15 |
| `Microsoft.EntityFrameworkCore.Design` | 10.0.15 |
| `Npgsql.EntityFrameworkCore.PostgreSQL` | 10.0.0 |
| `System.IdentityModel.Tokens.Jwt` | 8.19.2 |
| `Swashbuckle.AspNetCore` | 10.0.1 |
| `xunit` | 2.9.3 |
| `Microsoft.AspNetCore.Mvc.Testing` | 10.0.15 |
| `Testcontainers.PostgreSql` | 4.17.0 |