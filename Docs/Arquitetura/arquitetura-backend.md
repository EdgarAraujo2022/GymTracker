# Arquitetura Backend — Workout Tracker

## 1. Objetivo

Este documento define a arquitetura técnica e as diretrizes para o desenvolvimento do backend do Workout Tracker.

O objetivo é construir uma API segura, organizada, testável e preparada para evolução, utilizando boas práticas de arquitetura e desenvolvimento.

O backend será responsável por:

- Autenticação e autorização dos usuários.
- Gerenciamento dos dados de cada usuário.
- Aplicação das regras de negócio.
- Persistência dos dados.
- Disponibilização de endpoints REST para o frontend.
- Registro e consulta do histórico de execução dos treinos.
- Garantia de integridade e isolamento dos dados.

A arquitetura deverá acompanhar a evolução do produto sem introduzir complexidade desnecessária.

---

## 2. Tecnologias

| Tecnologia | Utilização |
|---|---|
| .NET 10 | Plataforma principal |
| ASP.NET Core Web API | Construção da API REST |
| C# | Linguagem de programação |
| PostgreSQL | Banco de dados relacional |
| Entity Framework Core 10 | ORM e persistência |
| Npgsql | Provider PostgreSQL para EF Core |
| ASP.NET Core Identity | Gerenciamento de usuários e credenciais |
| JWT Bearer | Autenticação da API |
| Swagger / OpenAPI | Documentação dos endpoints |
| xUnit | Testes automatizados |
| FluentValidation ou validação nativa | Validação de entradas |
| Logging nativo do ASP.NET Core | Registro de eventos e erros |

As bibliotecas externas deverão ser utilizadas somente quando trouxerem benefício concreto.

---

## 3. Estilo arquitetural

Adotar Clean Architecture, organizada como um Monólito Modular.

A aplicação será um único backend, organizado por responsabilidades e funcionalidades do domínio.

Não utilizar microsserviços nesta primeira versão.

### Princípios

- Separação clara de responsabilidades.
- Baixo acoplamento entre camadas.
- Alta coesão.
- Inversão de dependência.
- Regras de negócio independentes de infraestrutura.
- Código testável.
- Contratos explícitos entre as camadas.
- Segurança aplicada no backend.
- Evolução incremental.

### Regra de dependência

As dependências devem apontar para dentro da arquitetura.

- Domain não depende de nenhuma outra camada.
- Application depende de Domain.
- Infrastructure implementa contratos definidos pelas camadas internas.
- API é a porta de entrada e faz a composição das dependências.

Nenhuma regra de negócio deverá depender diretamente de PostgreSQL, Entity Framework ou ASP.NET Core.

---

## 4. Estrutura da solução

Estrutura inicial sugerida:

```text
WorkoutTracker.sln
│
├── src/
│   ├── WorkoutTracker.Api/
│   │   ├── Controllers/
│   │   ├── Middlewares/
│   │   ├── Filters/
│   │   ├── Extensions/
│   │   ├── Configuration/
│   │   ├── HealthChecks/
│   │   ├── Program.cs
│   │   └── appsettings.json
│   │
│   ├── WorkoutTracker.Application/
│   │   ├── Abstractions/
│   │   ├── Common/
│   │   ├── Features/
│   │   │   ├── Authentication/
│   │   │   ├── Users/
│   │   │   ├── MuscleGroups/
│   │   │   ├── Exercises/
│   │   │   ├── WorkoutGroups/
│   │   │   ├── Workouts/
│   │   │   ├── WorkoutExecution/
│   │   │   └── WorkoutHistory/
│   │   └── DependencyInjection.cs
│   │
│   ├── WorkoutTracker.Domain/
│   │   ├── Entities/
│   │   ├── Enums/
│   │   ├── ValueObjects/
│   │   ├── Exceptions/
│   │   └── Common/
│   │
│   └── WorkoutTracker.Infrastructure/
│       ├── Persistence/
│       │   ├── Context/
│       │   ├── Configurations/
│       │   ├── Migrations/
│       │   └── Seed/
│       ├── Identity/
│       ├── Authentication/
│       ├── Repositories/
│       ├── Services/
│       └── DependencyInjection.cs
│
└── tests/
    ├── WorkoutTracker.Domain.Tests/
    ├── WorkoutTracker.Application.Tests/
    ├── WorkoutTracker.Infrastructure.Tests/
    └── WorkoutTracker.Api.Tests/
```

A estrutura poderá ser ajustada conforme a implementação evoluir, desde que os princípios arquiteturais sejam preservados.

---

## 5. Responsabilidade de cada camada

### 5.1. API

Projeto: `WorkoutTracker.Api`

Responsável pela comunicação HTTP com o frontend.

Responsabilidades:

- Receber requisições.
- Disponibilizar endpoints.
- Executar autenticação e autorização.
- Validar o contrato de entrada.
- Encaminhar operações para Application.
- Converter resultados em respostas HTTP.
- Configurar middlewares.
- Configurar Swagger.
- Configurar CORS.
- Configurar Health Checks.
- Configurar tratamento global de exceções.

Os Controllers deverão ser simples e não conter regras de negócio.

### 5.2. Application

Projeto: `WorkoutTracker.Application`

Responsável pela execução dos casos de uso da aplicação.

Exemplos:

- Criar grupo muscular.
- Atualizar grupo muscular.
- Cadastrar exercício.
- Criar grupo de treino.
- Criar treino.
- Iniciar execução de treino.
- Registrar série realizada.
- Finalizar execução.
- Consultar histórico.

Organização sugerida:

```text
Features/
└── Workouts/
    ├── Create/
    │   ├── CreateWorkoutRequest.cs
    │   ├── CreateWorkoutHandler.cs
    │   └── CreateWorkoutValidator.cs
    ├── Update/
    ├── GetById/
    ├── GetAll/
    └── Deactivate/
```

Cada funcionalidade deverá concentrar seus contratos, validações e lógica de aplicação.

Utilizar serviços de aplicação ou handlers para organizar os casos de uso.

Não é obrigatório implementar CQRS em toda a aplicação.

Não utilizar MediatR ou outra biblioteca de mensageria interna sem necessidade comprovada.

### 5.3. Domain

Projeto: `WorkoutTracker.Domain`

Responsável pelo núcleo do negócio.

Contém:

- Entidades.
- Enums.
- Value Objects.
- Regras de domínio.
- Exceções específicas do domínio.

Exemplos de entidades:

- User.
- MuscleGroup.
- Exercise.
- WorkoutGroup.
- Workout.
- WorkoutExercise.
- WorkoutExecution.
- WorkoutExecutionExercise.
- WorkoutExecutionSet.

As entidades deverão proteger suas próprias regras e invariantes.

O Domain não deverá conhecer Controllers, DTOs HTTP, DbContext ou componentes do Entity Framework.

### 5.4. Infrastructure

Projeto: `WorkoutTracker.Infrastructure`

Responsável pelos detalhes técnicos e integrações externas.

Responsabilidades:

- Configuração do Entity Framework Core.
- DbContext.
- Mapeamentos das entidades.
- Migrations.
- Persistência no PostgreSQL.
- Implementação de repositórios, quando necessários.
- Integração com ASP.NET Core Identity.
- Implementação de autenticação e geração de tokens.
- Serviços técnicos.

A camada implementa os contratos definidos pela Application quando houver necessidade de abstrair uma dependência externa.

Evitar criar interfaces e repositórios sem uma justificativa real.

---

## 6. Banco de dados — PostgreSQL

Banco de dados: PostgreSQL.

Nome inicial: `workout_tracker`.

Host: `localhost`.

Porta: `5432`.

Usuário de desenvolvimento informado: `admin`.

SSL: desabilitado no ambiente local informado.

### 6.1. Configuração de conexão

A conexão deverá ser configurada por meio de configuração externa, sem credenciais fixas no código-fonte.

Exemplo de configuração:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": ""
  }
}
```

Em desenvolvimento, utilizar User Secrets do .NET para armazenar a connection string.

Em homologação e produção, utilizar variáveis de ambiente ou serviço seguro de gerenciamento de segredos.

Exemplo de connection string:

```text
Host=localhost;Port=5432;Database=workout_tracker;Username=admin;Password=<SENHA>;SSL Mode=Disable
```

Não versionar senhas ou connection strings contendo credenciais reais.

### 6.2. Entity Framework Core

Utilizar:

- Entity Framework Core 10.
- Npgsql.EntityFrameworkCore.PostgreSQL.
- Migrations para evolução do banco.
- Fluent API para configuração dos relacionamentos.

A versão do provider Npgsql deverá ser compatível com a versão do EF Core utilizada.

### 6.3. Diretrizes de persistência

- Utilizar migrations para evolução do banco.
- Não utilizar criação automática de tabelas em produção.
- Definir chaves primárias e estrangeiras.
- Configurar índices para consultas frequentes.
- Utilizar relacionamentos explícitos.
- Definir tamanho máximo para campos textuais.
- Utilizar precisão adequada para valores decimais.
- Configurar exclusão em cascata somente quando for segura e intencional.
- Utilizar transações quando uma operação envolver múltiplas alterações que precisem ser atômicas.
- Utilizar `AsNoTracking()` em consultas somente leitura.
- Evitar carregar relacionamentos desnecessários.
- Evitar consultas N+1.
- Utilizar paginação nas listagens que possam crescer.

### 6.4. Convenções

- Tabelas e colunas com nomenclatura consistente.
- Chaves primárias com identificadores únicos.
- Datas armazenadas preferencialmente em UTC.
- Conversão de datas para o fuso local na apresentação.
- Campos de auditoria quando necessários.

Campos de auditoria recomendados:

- CreatedAt.
- UpdatedAt.
- IsActive.

A necessidade de cada campo deverá ser avaliada por entidade.

### 6.5. Exclusão lógica

Para cadastros que possuem histórico ou relacionamentos, priorizar inativação em vez de exclusão física.

A exclusão física deverá ser permitida somente quando não comprometer integridade, histórico ou regras de negócio.

---

## 7. Organização do domínio

O Workout Tracker deverá manter os seguintes relacionamentos:

```text
User
 │
 ├── MuscleGroups
 │    └── Exercises
 │
 └── WorkoutGroups
      └── Workouts
           └── WorkoutExercises
                └── Exercise
```

A execução deverá manter os dados históricos independentes da configuração atual do treino:

```text
WorkoutExecution
 │
 ├── WorkoutExecutionExercises
 │    └── WorkoutExecutionSets
 │
 └── User
```

### Regras importantes

- Cada usuário possui seus próprios grupos musculares.
- Cada usuário possui seus próprios exercícios.
- Cada usuário possui seus próprios grupos de treino.
- Cada usuário possui seus próprios treinos.
- Um exercício poderá ser reutilizado em vários treinos.
- Cada associação entre exercício e treino poderá ter configurações próprias.
- Uma execução deverá registrar os dados efetivamente realizados.
- Alterações futuras no treino não poderão modificar o histórico de execuções anteriores.

A propriedade de registros filhos deverá ser obtida por meio dos relacionamentos com seus registros proprietários, quando aplicável.

Não é necessário duplicar UserId em todas as tabelas indiscriminadamente. Entretanto, poderá ser mantido quando houver justificativa de segurança, integridade, desempenho ou simplificação de consultas.

---

## 8. Autenticação e autorização

A aplicação será multiusuário.

Cada usuário terá seus próprios dados e não poderá acessar informações de outros usuários.

### Autenticação

Utilizar ASP.NET Core Identity para gerenciamento de usuários e credenciais.

Utilizar JWT Bearer para autenticação das chamadas à API.

Avaliar a implementação de refresh tokens com rotação, revogação e armazenamento seguro.

Requisitos:

- Cadastro de usuário.
- Login.
- Logout com revogação do mecanismo de renovação da sessão.
- Recuperação de senha.
- Alteração de senha.
- Confirmação de e-mail.
- Controle de expiração dos tokens.

Não armazenar senhas em texto puro.

Utilizar os mecanismos de hash e armazenamento de senhas do Identity.

### Autorização

Todos os endpoints que manipulam dados particulares deverão exigir autenticação.

O backend deverá identificar o usuário autenticado por meio das claims do token.

Nunca confiar em UserId enviado pelo frontend para determinar o proprietário dos dados.

Ao consultar um treino, a aplicação deverá verificar se aquele treino pertence ao usuário autenticado.

Não basta localizar o registro pelo identificador.

A validação de propriedade deverá ser aplicada em consultas, alterações, inativações e execuções.

Não permitir acesso cruzado entre usuários, mesmo quando alguém conhecer o identificador de um registro.

---

## 9. Contratos da API

A API deverá seguir padrões REST.

Exemplos:

```text
/api/auth/register
/api/auth/login
/api/auth/refresh

/api/muscle-groups
/api/exercises
/api/workout-groups
/api/workouts

/api/workout-executions
/api/workout-executions/{id}
/api/workout-executions/{id}/sets
/api/workout-executions/{id}/finish
```

Os endpoints definitivos deverão ser definidos conforme os casos de uso.

### Métodos HTTP

| Método | Finalidade |
|---|---|
| GET | Consultar |
| POST | Criar ou executar uma operação |
| PUT | Substituir ou atualizar um recurso |
| PATCH | Atualizar parcialmente |
| DELETE | Excluir quando permitido |

### Status HTTP

| Status | Utilização |
|---|---|
| 200 | Operação realizada com sucesso |
| 201 | Recurso criado |
| 204 | Operação concluída sem conteúdo |
| 400 | Requisição inválida |
| 401 | Não autenticado |
| 403 | Sem autorização |
| 404 | Registro não encontrado ou não acessível |
| 409 | Conflito de negócio |
| 422 | Erro de validação de negócio, quando adotado |
| 500 | Erro interno |

Padronizar respostas de erro utilizando ProblemDetails, evitando expor detalhes internos da aplicação.

---

## 10. Validação e tratamento de erros

A validação deverá acontecer em duas etapas:

**Validação de entrada:**

- Campos obrigatórios.
- Formatos.
- Limites de tamanho.
- Valores permitidos.

**Validação de negócio:**

- Propriedade dos registros.
- Relacionamentos válidos.
- Estado atual das entidades.
- Regras específicas do domínio.

Não depender exclusivamente das validações do Angular.

Toda regra importante deverá ser protegida no backend.

Implementar tratamento global de exceções.

Não retornar StackTrace, connection strings, senhas ou detalhes internos ao frontend.

---

## 11. Segurança

Aplicar boas práticas de segurança desde o início.

- HTTPS obrigatório em ambientes produtivos.
- Segredos fora do código-fonte.
- Utilizar User Secrets em desenvolvimento.
- Utilizar variáveis de ambiente ou serviço seguro de segredos em produção.
- Configurar CORS com origens permitidas.
- Utilizar autenticação e autorização nos endpoints privados.
- Validar propriedade dos dados no servidor.
- Proteger contra SQL Injection utilizando os mecanismos parametrizados do EF Core.
- Limitar tamanho de requisições e uploads.
- Validar arquivos enviados.
- Não armazenar tokens ou senhas em logs.
- Configurar rate limiting principalmente nos endpoints de autenticação.
- Manter dependências atualizadas.

---

## 12. Logs e observabilidade

Utilizar o sistema de logging do ASP.NET Core.

Registrar eventos relevantes:

- Erros não tratados.
- Falhas de autenticação.
- Falhas de autorização.
- Operações importantes.
- Problemas de persistência.
- Falhas em integrações.

Quando necessário, utilizar logs estruturados.

Adicionar:

- Health Check da aplicação.
- Health Check de conexão com banco.
- Identificação de requisições por TraceId.
- Métricas e monitoramento quando a infraestrutura justificar.

Não registrar informações pessoais desnecessárias.

---

## 13. Testes automatizados

Criar testes desde o início do desenvolvimento.

### Domain Tests

Validar:

- Regras das entidades.
- Invariantes.
- Estados permitidos.
- Regras de execução.

### Application Tests

Validar:

- Casos de uso.
- Regras de negócio.
- Validações.
- Autorização por propriedade dos dados.
- Cenários de sucesso e falha.

### Infrastructure Tests

Validar:

- Mapeamentos.
- Persistência.
- Relacionamentos.
- Migrations.
- Consultas importantes.

### API Tests

Validar:

- Endpoints.
- Autenticação.
- Autorização.
- Códigos HTTP.
- Contratos de resposta.
- Isolamento entre usuários.

Priorizar testes unitários para regras de negócio e testes de integração para persistência e API.

---

## 14. Convenções de desenvolvimento

- Utilizar async/await nas operações de I/O.
- Utilizar CancellationToken nos fluxos assíncronos.
- Evitar métodos excessivamente grandes.
- Evitar classes com múltiplas responsabilidades.
- Evitar lógica de negócio em Controllers.
- Evitar exposição direta das entidades do Domain na API.
- Utilizar DTOs específicos para entrada e saída.
- Evitar abstrações desnecessárias.
- Manter nomes claros e consistentes.
- Não duplicar regras de negócio.
- Não utilizar async void.
- Não utilizar Task.Run para operações normais de banco de dados.
- Não utilizar consultas síncronas em operações de I/O.
- Não retornar entidades do Entity Framework diretamente ao frontend.

---

## 15. Ambientes e configurações

Manter configurações separadas por ambiente:

- Development.
- Homologation.
- Production.

As configurações específicas deverão ser carregadas por ambiente.

Não armazenar credenciais reais nos arquivos versionados.

A configuração de banco deverá permitir alternar entre ambientes sem alterar o código.

O ambiente local utilizará o PostgreSQL disponível em localhost:5432.

Homologação e produção poderão utilizar PostgreSQL hospedado em provedores externos.

---

## 16. Estratégia de evolução

O desenvolvimento deverá ocorrer de forma incremental.

Ordem sugerida:

1. Estrutura da solução e configurações.
2. Configuração do PostgreSQL e Entity Framework Core.
3. Autenticação e gerenciamento de usuários.
4. Grupos Musculares.
5. Exercícios.
6. Grupos de Treino.
7. Treinos.
8. Execução de Treinos.
9. Histórico de Treinos.
10. Melhorias de desempenho, observabilidade e segurança.

Cada funcionalidade deverá possuir:

- Entidades e regras necessárias.
- Caso de uso na Application.
- Persistência na Infrastructure.
- Endpoints na API.
- Validações.
- Testes automatizados.
- Documentação atualizada.

Não implementar todo o backend de uma só vez.

---

## 17. Diretrizes para desenvolvimento com GitHub Copilot

Antes de implementar qualquer funcionalidade:

1. Ler este documento.
2. Ler o documento funcional correspondente em docs/funcionalidades/.
3. Analisar a estrutura atual da solução.
4. Verificar padrões já implementados.
5. Identificar dependências e impactos.
6. Apresentar dúvidas quando houver regras indefinidas.

Durante a implementação:

- Respeitar a arquitetura.
- Implementar somente o escopo solicitado.
- Não criar abstrações sem necessidade.
- Não alterar funcionalidades existentes sem justificativa.
- Não duplicar entidades ou regras.
- Criar migrations quando houver alterações no modelo de dados.
- Criar ou atualizar testes.

Ao finalizar:

- Executar build.
- Executar testes.
- Informar arquivos criados e alterados.
- Informar migrations geradas.
- Documentar decisões técnicas.
- Apresentar pendências.

---

## 18. Decisões arquiteturais

| Decisão | Padrão |
|---|---|
| Estilo arquitetural | Clean Architecture |
| Organização | Monólito Modular |
| Backend | ASP.NET Core .NET 10 |
| Banco de dados | PostgreSQL |
| ORM | Entity Framework Core 10 |
| Provider | Npgsql |
| Autenticação | ASP.NET Core Identity + JWT |
| Comunicação | REST |
| Validação | Application e Domain |
| Persistência | EF Core |
| Testes | xUnit |
| CQRS | Utilizar quando agregar valor |
| MediatR | Não obrigatório |
| Microsserviços | Não utilizar nesta fase |
| Cache | Não adicionar inicialmente sem necessidade |
| Mensageria | Não adicionar inicialmente sem necessidade |

Este documento é a referência arquitetural inicial do backend do Workout Tracker. Decisões futuras poderão evoluir conforme necessidades reais do produto, desde que sejam documentadas e justificadas.

## 19. Implementação inicial de autenticação

A solução inicial foi criada em `BackEnd/` com projetos separados para API, Application, Domain, Infrastructure e testes xUnit. A dependência entre camadas segue as regras da seção 3.

Decisões aplicadas:

- PostgreSQL local usa o database `workout_tracker`; credenciais e chave JWT ficam em User Secrets.
- Identity usa `Guid` e persiste consentimento com data/hora UTC e versões legais. O cadastro permanece indisponível até as versões estarem configuradas.
- O access token expira em 15 minutos. A sessão usa 120 minutos de inatividade, atividade atualizada em endpoints autenticados e limite absoluto configurável, inicialmente 30 dias.
- Refresh tokens aleatórios são persistidos somente como hash, rotacionados a cada renovação e revogam a sessão se houver replay. O cliente recebe o token em cookie HttpOnly; refresh e logout validam a origem.
- A caixa de saída de e-mail em memória só é registrada em Development. Nenhum provedor de envio ou armazenamento de chaves Data Protection para produção está definido.
- O backend inicial atualiza nome e senha, mas não altera e-mail. A experiência de sessão durante uma execução de treino continua pendente.

Os contratos HTTP, comandos de execução e diferenças em relação ao frontend mockado estão em `BackEnd/README.md`.