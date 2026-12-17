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

Issuer `WorkoutTracker.Api`, audience `WorkoutTracker.Angular` e expiração de access token de 15 minutos estão em `appsettings.json`. A chave de assinatura deve ser Base64 com ao menos 256 bits. Por padrão, o cadastro retorna `503` até as duas versões legais estarem configuradas e o envio de e-mail estar disponível.

As minutas em `Docs/Legal/` usam `draft-1` e não representam aprovação jurídica. Para testes fechados e isolados, sem usuários ou dados reais, é possível configurar temporariamente `Legal__TermsVersion=draft-1` e `Legal__PrivacyPolicyVersion=draft-1` no servidor e reiniciar a API. Antes de disponibilizar o serviço a usuários reais, publique documentos revisados e configure os identificadores correspondentes.

Em Development, e-mails são armazenados apenas em memória e podem ser inspecionados em `GET /api/dev/emails`. Esse endpoint e os tokens contidos nas mensagens não existem em outros ambientes. Homologação e produção precisam configurar um provedor de e-mail e armazenamento persistente/compartilhado de chaves ASP.NET Data Protection; esses serviços ainda não foram escolhidos.

### Modo temporário sem envio de e-mail

`Authentication:AllowUnverifiedEmail` é `false` por padrão. Para habilitar localmente:

```sh
dotnet user-secrets set "Authentication:AllowUnverifiedEmail" "true" --project BackEnd/src/WorkoutTracker.Api/WorkoutTracker.Api.csproj
```

Reinicie a API. Em outros ambientes, a configuração equivalente é a variável `Authentication__AllowUnverifiedEmail=true`; ela não configura um provedor de e-mail nem substitui HTTPS, configuração de segurança e versões legais aprovadas. Configure todas as instâncias igualmente.

Nesse modo, contas permanecem com e-mail não confirmado, mas podem entrar e renovar sessões. O cadastro não envia e-mails e a recuperação e o reenvio retornam `503`. Ao voltar a `false` e reiniciar todas as instâncias, sessões de contas não confirmadas são recusadas ou revogadas na próxima utilização, até confirmarem o endereço. Não há recuperação para endereço ainda não confirmado; configure um provedor antes de reativar a confirmação.

**Risco de titularidade:** qualquer pessoa pode cadastrar o e-mail de outra. Confirmar o endereço depois não prova quem criou os dados e pode permitir ao titular do endereço recuperar acesso a dados criados por terceiros. Antes de usar com pessoas reais ou migrar contas existentes, defina e implemente um procedimento seguro para titularidade e disputas. A aplicação ainda não possui esse procedimento.

### Login Google

Configure um cliente OAuth do tipo aplicativo da Web no Google, com `http://localhost` e `http://localhost:4200` como origens JavaScript para testes. Configure o ID público localmente e reinicie a API:

```sh
dotnet user-secrets set "Authentication:Google:ClientId" "<id-do-cliente-google>" --project BackEnd/src/WorkoutTracker.Api/WorkoutTracker.Api.csproj
```

Em outros ambientes, utilize `Authentication__Google__ClientId` e configure a origem HTTPS correspondente no Google e em CORS. Sem ID, o login Google fica indisponível. O botão utiliza Google Identity Services com callback JavaScript, portanto não exige URI de redirecionamento nem segredo de cliente neste fluxo. Não coloque segredos no frontend ou no repositório.

O backend valida assinatura, emissor, audiência, expiração, e-mail verificado e nonce, e usa o `sub` do Google como vínculo no Identity. O nonce fica em cookie HttpOnly protegido e expira após dez minutos; a requisição de login valida a origem. Uma conta nova exige aceite das versões legais atuais e não tem senha local. Uma conta pré-existente com o mesmo e-mail não é vinculada: deve usar a forma de login original. Não há criação de senha via recuperação para contas apenas Google.

Para produção, use projeto/cliente e origens adequados, HTTPS, chaves Data Protection persistentes compartilhadas entre instâncias, e revise o estado de publicação, usuários de teste e exigências do Google. As versões locais `draft-1` não estão aprovadas para usuários reais.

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

A migration `SharedExerciseCatalog` preserva os exercícios existentes, copiando o proprietário do grupo muscular, e adiciona quatro grupos e 18 exercícios compartilhados. A reversão é bloqueada enquanto existirem cadastros compartilhados, pois eles podem estar ligados a treinos ou histórico.

A migration `AddArmAndAbdominalCatalog` acrescenta 12 exercícios compartilhados de Bíceps, Tríceps e Abdômen, reutilizando grupos padrão existentes ativos ou criando os ausentes. Ela interrompe a aplicação se houver grupos padrão duplicados ou inativos para esses nomes, ou exercícios padrão com os mesmos nomes nos respectivos grupos. Sua reversão é bloqueada para evitar perda de relacionamentos e histórico; qualquer reversão exige tratamento manual dos dados.

A migration `AddDefaultMuscleGroupImages` associa imagens estáticas aos seis grupos padrão inicialmente fornecidos. Ela exige um único grupo padrão de cada nome e não substitui imagens existentes; a reversão remove apenas as referências correspondentes.

A migration `AddStretchingAndCardioGroups` acrescenta a imagem de Ombros e os grupos padrão Alongamento e Cardio, sem alterar grupos pessoais. Ela interrompe a aplicação se Ombros já tiver imagem ou se os novos grupos padrão já existirem. A reversão é bloqueada para proteger eventuais relacionamentos e histórico.

A migration `AddMachineAndBarExercises` adiciona cinco variantes padrão de máquinas e barra W, com imagens estáticas. Ela preserva registros padrão correspondentes e rejeita conflitos; exercícios pessoais de outros ambientes não são convertidos automaticamente. No banco local, os cinco exercícios pessoais solicitados foram promovidos separadamente, preservando seus IDs e relacionamentos.

A migration `AddLowerUpperExerciseCatalog` acrescenta sete exercícios padrão de pernas, costas e tríceps. A migration `AddLowerUpperExerciseImages` associa as quatro imagens adicionadas posteriormente e renomeia Pullover barra para Pullover na polia, sem alterar snapshots existentes. As migrations não alteram exercícios pessoais e interrompem a aplicação em caso de conflitos.

A migration `AddCardioExecutions` cria os registros independentes de cardio e acrescenta Esteira, Bicicleta, Elíptico e Escada ao grupo padrão Cardio, preservando exercícios padrão já existentes com o mesmo nome. A reversão é bloqueada para proteger os dados. Cardio concluído aparece no calendário UTC e não altera o ciclo de treino.

A migration `AddLowerBodyMachineExercises` acrescenta Afundo, Adutora, Mesa flexora, Stiff halteres, Hip thrust e Abdutora ao catálogo padrão de Pernas, com imagens estáticas. Ela não altera exercícios pessoais e bloqueia a reversão para proteger os relacionamentos e o histórico.

A migration `AddBodyMeasurements` cria a tabela `BodyMeasurements`, com peso e medidas por usuário e data, sem alterar dados existentes. A reversão é bloqueada para proteger os registros.

A migration `AddBodyComposition` acrescenta a `BodyMeasurements` as colunas opcionais do exame de bioimpedância. Aplique-a antes de publicar a API, que passa a ler essas colunas. A reversão também é bloqueada.

Execuções de treino e cardio concluídas retornam `estimatedCalories`, calculado na consulta a partir do peso registrado, sem coluna no banco; sem peso ou séries, o valor é `null`. As regras estão em `Docs/Funcionalidades/estimativaCalorias.md`.

## Executar e testar

```sh
dotnet run --project BackEnd/src/WorkoutTracker.Api/WorkoutTracker.Api.csproj
npm --prefix FrontEnd start -- --host 127.0.0.1 --port 4200
npm --prefix FrontEnd test -- --watch=false
dotnet test BackEnd/WorkoutTracker.sln
```

Swagger: `/swagger`. Health check: `/health`. O CORS de Development permite `http://localhost:4200`.

O `npm start` do frontend utiliza `FrontEnd/proxy.conf.json` para encaminhar `/api` a `http://localhost:5225`. Isso mantém as chamadas e o cookie de refresh na origem do frontend durante o desenvolvimento. Inicie o backend antes do frontend.

No build de produção, o interceptor encaminha chamadas `/api/` para a origem configurada em `FrontEnd/src/environments/environment.production.ts`; arquivos e chamadas externas não recebem o token. O site Angular da MonsterASP usa `FrontEnd/public/web.config` para servir o `index.html` nas rotas do Angular e disponibilizar arquivos Markdown como texto. Configure `Frontend__BaseUrl` e ambas as entradas `Cors__AllowedOrigins__0` e `Cors__AllowedOrigins__1` para a origem HTTPS do frontend, sem barra final, na API. Configure a mesma origem no cliente Google e habilite HTTPS nos dois sites. Como os cookies são `SameSite=Lax`, os sites devem ser considerados do mesmo site pelo navegador; valide login, renovação de sessão e Google no ambiente real. Um domínio externo diferente pode exigir outra arquitetura ou alteração de cookies e proteção CSRF.

Os testes de Infrastructure e de integração HTTP de grupos musculares, exercícios e treinos criam PostgreSQL efêmero por meio de Testcontainers e não utilizam o banco de desenvolvimento.

## Endpoints

| Método | Endpoint | Acesso | Resultado principal |
|---|---|---|---|
| GET | `/api/auth/registration-policy` | Público | Versões legais e `emailConfirmationRequired`; `503` se versões não configuradas |
| POST | `/api/auth/register` | Público | `201` com `emailConfirmationRequired`; recebe `name`, `email`, `password`, `termsAccepted`, `termsVersion`, `privacyPolicyVersion`; duplicidade `409` |
| POST | `/api/auth/email-confirmation` | Público | `202` genérico; `503` quando envio indisponível |
| POST | `/api/auth/email-confirmation/resend` | Público | `202` genérico; `503` quando envio indisponível |
| POST | `/api/auth/email-confirmation/confirm` | Público | `204`; recebe `userId` (`Guid`) e `token`; inválido/expirado/usado `400` |
| POST | `/api/auth/login` | Público | `200` com `accessToken`, expiração e perfil; refresh token em cookie HttpOnly; falha `401` genérica |
| GET | `/api/auth/google/challenge` | Público | ID público e nonce para o botão; cookie HttpOnly temporário; `503` se não configurado |
| POST | `/api/auth/google` | Origin permitido + cookie de desafio | Valida credencial; `200` com sessão ou solicitação de aceite; e-mail já cadastrado `409` |
| POST | `/api/auth/refresh` | Cookie + Origin permitido | `200`, rotaciona cookie e access token; sessão inválida `401` |
| POST | `/api/auth/logout` | Cookie + Origin permitido | `204`; revoga a sessão e remove o cookie |
| POST | `/api/auth/password/forgot` | Público | `202` genérico; `503` quando envio indisponível |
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
| GET | `/api/muscle-groups/{id}` | Bearer | Consulta grupo padrão ou próprio, inclusive inativo; inexistente ou de outro usuário `404` |
| POST | `/api/muscle-groups` | Bearer | Cria grupo ativo com `name` e `description` opcional; `201` com Location |
| PUT | `/api/muscle-groups/{id}` | Bearer | Altera `name` e `description` sem alterar proprietário ou status |
| PUT | `/api/muscle-groups/{id}/active` | Bearer | Recebe `isActive` para ativar ou inativar |
| GET | `/api/exercises` | Bearer | Lista exercícios ativos; `?includeInactive=true` inclui inativos |
| GET | `/api/exercises/{id}` | Bearer | Consulta exercício padrão ou próprio, inclusive inativo; inexistente ou de outro usuário `404` |
| POST | `/api/exercises` | Bearer | Cria exercício ativo com `muscleGroupId`, `name` e `description` opcional; `201` com Location |
| PUT | `/api/exercises/{id}` | Bearer | Altera grupo muscular, nome e descrição, sem alterar status |
| PUT | `/api/exercises/{id}/active` | Bearer | Recebe `isActive` para ativar ou inativar |
| PUT | `/api/exercises/{id}/image` | Bearer | Recebe `file` multipart JPEG/PNG de até 10 MB e 100 megapixels para exercício pessoal |
| DELETE | `/api/exercises/{id}/image` | Bearer | Remove a referência atual; versões históricas são preservadas |
| GET | `/api/exercises/{id}/images/{version}/{extension}` | Bearer | Retorna uma versão privada da imagem para o proprietário |
| POST | `/api/workouts` | Bearer | Cria treino e associa exercícios ativos padrão ou próprios; `201` com Location |
| GET | `/api/workouts?workoutGroupId={id}` | Bearer | Lista treinos ativos próprios, na ordem configurada; `includeInactive=true` inclui inativos |
| GET | `/api/workouts/{id}` | Bearer | Consulta treino próprio; inexistente ou de outro usuário `404` |
| GET | `/api/workouts/{id}/active-execution` | Bearer | Snapshot da execução ativa, inclusive de treino inativo; sem execução `204`; treino alheio/inexistente `404` |
| GET | `/api/exercises/{id}/history` | Bearer | Séries próprias de execuções concluídas do exercício padrão ou próprio, da mais recente à mais antiga |
| GET | `/api/cardio/exercises` | Bearer | Exercícios ativos do grupo padrão Cardio, compartilhados ou próprios |
| GET | `/api/cardio/active` | Bearer | Cardio próprio em andamento ou pausado; sem registro `204` |
| GET | `/api/cardio/{id}` | Bearer | Consulta execução própria; inexistente ou de outro usuário `404` |
| POST | `/api/cardio` | Bearer | Inicia cronômetro com `exerciseId`; outro cardio ativo `409` |
| POST | `/api/cardio/manual` | Bearer | Registra `exerciseId`, `durationSeconds`, `distanceKm` e `observation` opcionais; duração obrigatória |
| POST | `/api/cardio/{id}/pause` | Bearer | Pausa e persiste o tempo decorrido |
| POST | `/api/cardio/{id}/resume` | Bearer | Retoma cronômetro pausado |
| POST | `/api/cardio/{id}/finish` | Bearer | Finaliza com `distanceKm` e `observation` opcionais |
| DELETE | `/api/cardio/{id}` | Bearer | Descarta apenas atividade não finalizada |
| DELETE | `/api/cardio/history/{id}` | Bearer | Exclui definitivamente atividade finalizada; `204`, em andamento `409` |
| GET | `/api/body-measurements` | Bearer | Peso e medidas próprios, do registro mais recente ao mais antigo |
| GET | `/api/body-measurements/{id}` | Bearer | Consulta registro próprio; inexistente ou de outro usuário `404` |
| POST | `/api/body-measurements` | Bearer | Registra `measuredOn`, ao menos uma medida e, opcionalmente, um exame em `composition` (exige `weightKg`); `201` com Location; data já registrada `409` |
| PUT | `/api/body-measurements/{id}` | Bearer | Substitui a data, todas as medidas e o exame; data já registrada `409` |
| PUT | `/api/workouts/{id}` | Bearer | Altera `name`, `description` e `order`, preservando o grupo original |
| PUT | `/api/workouts/{id}/active` | Bearer | Recebe `isActive` para ativar ou inativar logicamente |
| POST | `/api/workouts/{id}/exercises` | Bearer | Inclui exercício ativo padrão ou próprio com prescrição; `201` e Location do treino atualizado |
| PUT | `/api/workouts/{id}/exercises/{workoutExerciseId}` | Bearer | Altera ordem, séries, repetições, descanso, peso sugerido e observação da associação |
| DELETE | `/api/workouts/{id}/exercises/{workoutExerciseId}` | Bearer | Remove logicamente a associação, preservando catálogo e histórico; `204` |
| GET | `/api/home?month={m}&year={a}` | Bearer | Retorna grupo atual, até cinco treinos da sequência do ciclo e execuções concluídas do mês UTC |
| POST | `/api/home/workout-groups/{id}/cycle/reset` | Bearer | Volta ao ciclo 1, preservando o histórico; ciclo já no início ou execução em andamento `409` |
| POST | `/api/home/workout-groups/{id}/cycle/next` | Bearer | Avança o ciclo após a conclusão de todos os treinos ativos e sem execução em andamento; caso contrário `409` |
| POST | `/api/workout-executions` | Bearer | Inicia execução de treino próprio; outra execução ativa do mesmo treino `409` |
| GET | `/api/workout-executions/{id}` | Bearer | Consulta execução própria, snapshot planejado e séries realizadas |
| PUT | `/api/workout-executions/{id}/exercises/{executionExerciseId}/sets/{number}` | Bearer | Registra ou atualiza a série; execução finalizada `409` |
| DELETE | `/api/workout-executions/{id}/exercises/{executionExerciseId}/sets/{number}` | Bearer | Exclui a série e retorna a execução; série inexistente `404`, execução finalizada `409` |
| POST | `/api/workout-executions/{id}/finish` | Bearer | Finaliza execução; segunda finalização `409` |
| DELETE | `/api/workout-executions/{id}` | Bearer | Exclui definitivamente execução finalizada e suas séries; `204`, em andamento `409` |

Erros usam `ProblemDetails`/`ValidationProblemDetails`. Endpoints de autenticação têm limitação de requisições. Refresh e logout exigem origem configurada para proteger o cookie contra CSRF.

Grupos usam ID inteiro gerado pelo banco e proprietário `Guid` obtido exclusivamente do token. O nome é obrigatório (até 100 caracteres), a descrição é opcional (até 500), e nomes repetidos são permitidos. O primeiro grupo cadastrado é selecionado automaticamente; inativar o atual remove a seleção, e reativá-lo não o seleciona novamente. `isCurrent` é retornado em consultas e alterações. As alterações são serializadas por usuário em transação e um índice único parcial impede mais de um grupo atual. Não há exclusão física. O endpoint de grupos ainda não inclui contagem de treinos; a Home retorna a quantidade do grupo atual.

Grupos musculares usam ID inteiro e proprietário `Guid` da autenticação, ou `UserId` nulo para os padrões compartilhados. As respostas incluem `isDefault`; os padrões não podem ser alterados ou inativados pelos usuários. O nome é obrigatório (até 100 caracteres), a descrição é opcional (até 500), e nomes repetidos são permitidos. Novos grupos pessoais são ativos; inativos podem ser consultados por ID ou com `includeInactive=true` e reativados. Não há exclusão física.

Exercícios pessoais têm `UserId` próprio, inclusive quando vinculados a um grupo padrão; `UserId` nulo identifica exercícios compartilhados. As respostas incluem `isDefault`, e alterações de padrões retornam `404`. A associação exige grupo padrão ou próprio ativo; grupos inexistentes ou de outro usuário retornam `404` e grupos inativos retornam `409`. A validação e a gravação são feitas sob bloqueio transacional do grupo para evitar associação simultânea à inativação. Exercícios existentes permanecem consultáveis quando o grupo é inativado; seu status pode ser alterado, mas editar os demais campos exige grupo ativo. Nome é obrigatório (até 100 caracteres), descrição opcional (até 500), nomes repetidos são permitidos, e não há exclusão física.

Treinos são vinculados a um grupo de treino, sem duplicar `UserId`. A criação exige ao menos um exercício ativo padrão ou próprio, com ordem única e configurações planejadas. A manutenção permite editar nome, descrição e ordem, ativar/inativar e incluir, configurar ou remover exercícios. O grupo original é preservado. Treinos inativos são omitidos da listagem padrão, mas podem ser consultados por ID ou com `includeInactive=true`.

A remoção de associações utiliza `IsRemoved`, sem apagar o exercício do catálogo ou o registro original. Índices únicos parciais consideram apenas a composição vigente, permitindo reinclusão do exercício e reutilização da ordem; duplicidades vigentes retornam `409`. Alterar uma configuração para uma ordem ocupada também retorna `409`; use uma ordem livre intermediária ao trocar posições. Ordem e séries são positivas, descanso aceita zero, repetições têm até 20 caracteres e observação até 500. Um treino sem composição vigente não pode iniciar execução. Associações/exercícios de outro usuário retornam `404`; novas inclusões de exercícios inativos retornam `409`.

Execuções guardam cópias do nome do treino, grupo, nome/descrição/imagem do exercício e configurações planejadas no momento do início. Séries reais são persistidas à parte e podem exceder as séries planejadas; um `PUT` com o mesmo número de série atualiza o registro existente. Carga aceita zero ou valores positivos, repetições e número da série devem ser positivos, e observação tem até 500 caracteres. Séries e finalização são serializadas por lock da execução; inícios são serializados por lock do grupo e protegidos por índice único parcial por treino em execução. Execuções concluídas permanecem no calendário e não são apagadas ao reiniciar o ciclo.

Editar ou inativar treinos e remover associações não altera snapshots de execuções iniciadas ou concluídas, nem impede registrar/finalizar uma execução já iniciada. Alterações cadastrais e de composição compartilham o lock do grupo com o início de execuções. A inclusão bloqueia os registros do catálogo durante a validação de propriedade/status e gravação. A Home reflete nome, ordem e composição atuais, sem associações removidas; inativos não aparecem para novas execuções e o estado de conclusão do ciclo e o calendário são preservados.

O ciclo atual é mantido por grupo. Avançar incrementa o número após a conclusão de todos os treinos ativos. Resetar volta ao ciclo 1 e marca as execuções anteriores do grupo com ciclo `0`, fora da contagem, sem apagar o histórico. Ambos exigem que não exista execução em andamento. É permitido repetir um treino concluído no mesmo dia; não é permitido manter duas execuções simultâneas do mesmo treino.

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
  "canResetCycle": false,
  "canAdvanceCycle": false
}
```

Na criação e edição da associação, `suggestedWeight` é opcional, em kg, não negativo, com até duas casas decimais e limite de 9999999999999999,99. `null` representa ausência de sugestão. O valor não restringe nem altera a carga real das séries.

Uma resposta de `GET /api/workout-executions/{id}` contém `id`, `workoutId`, nomes de treino/grupo preservados, `startedAt`, `finishedAt`, `status` e `exercises`. Cada exercício contém seu snapshot de descrição/imagem e planejamento (`plannedSets`, `plannedRepetitions`, `plannedRestSeconds`, `plannedWeight`, `plannedObservation`), além da lista `sets` com `number`, `load`, `repetitions`, `recordedAt` e `observation`. Execuções já existentes antes da inclusão do campo não recebem peso retroativamente.

### Imagens de grupos musculares e exercícios

Imagens de exercícios padrão continuam estáticas no frontend. Para exercícios pessoais, o backend valida e armazena JPEG/PNG em diretório privado, por usuário e exercício; `imageReference` aponta para uma versão acessível somente com autenticação. Referências não são aceitas diretamente nos contratos de cadastro e edição. Grupo muscular continua sem upload.

Por padrão os arquivos ficam em `src/WorkoutTracker.Api/storage/exercise-images`, fora de `wwwroot` e ignorados pelo Git. `ExerciseImages:Path` permite configurar um diretório persistente absoluto fora de qualquer diretório servido publicamente. Em produção é necessário configurar permissões, armazenamento persistente compartilhado entre instâncias e backup junto com o banco; não use armazenamento efêmero de container. As versões substituídas e removidas são mantidas para preservar snapshots históricos e podem crescer ao longo do tempo. Uma falha ao vincular uma imagem já gravada é registrada no log e pode deixar arquivo órfão; não há limpeza automática.

Cadastro/edição e envio de imagem são requisições separadas. A interface informa falha parcial e permite repetir o envio sem criar novamente o exercício. A imagem padrão ainda é fornecida pelo frontend.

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
| `Magick.NET-Q8-AnyCPU` | 15.1.1 |
| `System.IdentityModel.Tokens.Jwt` | 8.19.2 |
| `Swashbuckle.AspNetCore` | 10.0.1 |
| `xunit` | 2.9.3 |
| `Microsoft.AspNetCore.Mvc.Testing` | 10.0.15 |
| `Testcontainers.PostgreSql` | 4.17.0 |