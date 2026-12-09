# Arquitetura do Workout Tracker

**Versão:** 1.0  
**Status:** Proposta para validação

## 1. Objetivo

Definir a arquitetura técnica do Workout Tracker, estabelecendo padrões de organização, separação de responsabilidades, comunicação entre componentes e evolução tecnológica.

A arquitetura deverá atender inicialmente ao desenvolvimento do frontend com dados simulados (mocks), permitindo posteriormente a integração com um backend próprio.

O projeto deverá manter uma estrutura simples, organizada e preparada para evolução, evitando complexidade desnecessária.

## 2. Tecnologias

### 2.1. Frontend

- Angular.
- TypeScript.
- HTML.
- CSS/SCSS.

### 2.2. Backend futuro

- ASP.NET Core / .NET 10.
- API REST.
- PostgreSQL.
- Entity Framework Core.

### 2.3. Desenvolvimento

- Visual Studio Code.
- GitHub Copilot Business.
- Git para versionamento.

## 3. Princípios arquiteturais

A arquitetura deverá seguir os seguintes princípios:

- Simplicidade: evitar tecnologias e padrões desnecessários.
- Separação de responsabilidades: cada componente deverá possuir uma responsabilidade bem definida.
- Reutilização: componentes e serviços poderão ser reutilizados quando fizer sentido.
- Baixo acoplamento: as funcionalidades deverão evitar dependências desnecessárias entre si.
- Organização por funcionalidades: manter os arquivos relacionados próximos.
- Evolução: permitir a substituição dos mocks por uma API REST sem exigir reconstrução das telas.
- Manutenibilidade: facilitar futuras alterações e inclusão de novas funcionalidades.

## 4. Arquitetura do Frontend

O frontend será desenvolvido em Angular, utilizando organização por funcionalidades (Feature-Based Architecture).

As telas deverão ser responsáveis pela apresentação das informações e interação com o usuário.

O acesso aos dados deverá ocorrer por meio de serviços, evitando chamadas diretas a fontes de dados dentro dos componentes.

### 4.1. Estrutura de pastas

Estrutura inicial proposta:

```text
src/
├── app/
│   ├── core/
│   │   ├── auth/
│   │   ├── guards/
│   │   ├── interceptors/
│   │   └── services/
│   │
│   ├── shared/
│   │   ├── components/
│   │   ├── directives/
│   │   └── pipes/
│   │
│   ├── layout/
│   │   ├── main-layout/
│   │   ├── sidebar/
│   │   └── header/
│   │
│   ├── features/
│   │   ├── autenticacao/
│   │   ├── home/
│   │   ├── grupos-musculares/
│   │   ├── exercicios/
│   │   ├── grupos-treino/
│   │   ├── treinos/
│   │   └── execucao-treino/
│   │
│   ├── data-access/
│   │   ├── models/
│   │   ├── interfaces/
│   │   ├── services/
│   │   └── mocks/
│   │
│   ├── app.config.ts
│   └── app.routes.ts
│
├── assets/
│   ├── images/
│   └── icons/
│
├── styles/
│   ├── _variables.scss
│   ├── _mixins.scss
│   └── styles.scss
│
└── environments/
```

A estrutura poderá ser ajustada durante o desenvolvimento, desde que sejam preservados os princípios de organização e separação de responsabilidades.

Não será necessário criar antecipadamente todos os arquivos e diretórios.

### 4.2. Responsabilidades das pastas

**Core**

Contém recursos centrais da aplicação, como autenticação, proteção de rotas, interceptadores e serviços de infraestrutura compartilhados.

**Shared**

Contém componentes visuais, diretivas e pipes reutilizáveis entre diferentes funcionalidades.

**Layout**

Contém a estrutura visual principal da aplicação, incluindo menu lateral, cabeçalho e organização da área de conteúdo.

**Features**

Contém as funcionalidades do sistema, organizadas individualmente.

Cada funcionalidade deverá concentrar seus próprios componentes e recursos específicos.

**Data Access**

Centraliza os modelos, contratos de acesso aos dados, serviços e implementações de mocks.

**Assets**

Contém imagens, ícones e demais arquivos estáticos utilizados pela aplicação.

**Styles**

Centraliza os estilos globais, variáveis visuais e recursos compartilhados de CSS/SCSS.

## 5. Organização das funcionalidades

Cada funcionalidade deverá manter seus arquivos organizados conforme sua necessidade.

Exemplo:

```text
features/
└── exercicios/
    ├── components/
    ├── pages/
    ├── services/
    ├── models/
    └── exercicios.routes.ts
```

A organização interna poderá variar conforme a complexidade da funcionalidade.

Não criar componentes, serviços ou abstrações sem necessidade real.

## 6. Componentes e Interface

A aplicação deverá utilizar componentes reutilizáveis para elementos visuais compartilhados.

Exemplos:

- Botões.
- Cards.
- Campos de formulário.
- Modais.
- Tabelas.
- Menus.
- Indicadores de situação.
- Componentes de confirmação.
- Mensagens de sucesso e erro.

Os componentes deverão possuir responsabilidades bem definidas.

Regras:

- Evitar duplicação de código.
- Evitar componentes excessivamente grandes.
- Manter a lógica de negócio fora dos componentes visuais sempre que possível.
- Utilizar propriedades e eventos para comunicação entre componentes.
- Respeitar as definições do Design System.

## 7. Gerenciamento de Dados

Durante a primeira etapa, os dados serão simulados utilizando mocks.

A aplicação deverá possuir uma camada de serviços responsável pelo acesso aos dados.

As telas não deverão acessar diretamente os arquivos de mocks.

### 7.1. Funcionamento inicial

```text
Componente / Tela
       |
       v
Serviço da funcionalidade
       |
       v
Fonte de dados
       |
       v
Mock
```

### 7.2. Evolução futura

Quando o backend estiver disponível, a fonte de dados será substituída pela API REST.

```text
Componente / Tela
       |
       v
Serviço da funcionalidade
       |
       v
API REST
       |
       v
Backend .NET
```

O objetivo é preservar os componentes e contratos de acesso aos dados, reduzindo o impacto da integração futura.

### 7.3. Regras para utilização dos mocks

- Centralizar os dados simulados.
- Evitar duplicação de informações.
- Manter consistência entre as funcionalidades.
- Utilizar identificadores para relacionar os registros.
- Simular operações de consulta, inclusão, alteração e exclusão lógica quando aplicável.
- Não misturar dados fictícios diretamente nos componentes.
- Não utilizar os mocks como mecanismo de segurança ou persistência definitiva.

Exemplo: um exercício cadastrado deverá ser disponibilizado para seleção em diferentes treinos, respeitando as regras funcionais definidas.

## 8. Gerenciamento de Estado

Inicialmente, deverão ser utilizados os recursos nativos do Angular para gerenciamento de estado.

A solução deverá priorizar simplicidade.

Não será adotada inicialmente uma biblioteca externa de gerenciamento de estado, como NgRx.

O compartilhamento de informações entre componentes deverá ocorrer por meio de serviços e mecanismos apropriados do Angular.

A adoção de ferramentas adicionais poderá ser avaliada caso a complexidade da aplicação justifique.

## 9. Navegação e Rotas

A navegação deverá utilizar Angular Router.

Regras:

- Manter as rotas organizadas.
- Utilizar carregamento sob demanda (Lazy Loading) para as funcionalidades quando apropriado.
- Proteger rotas que exigem autenticação.
- Direcionar o usuário para a tela de login quando não estiver autenticado.
- Respeitar o fluxo de navegação definido em `docs/design/navegacao.md`.

## 10. Formulários e Validações

Os formulários deverão utilizar Reactive Forms do Angular.

Regras:

- Validar campos obrigatórios.
- Validar formatos e valores.
- Apresentar mensagens claras ao usuário.
- Manter as regras de validação organizadas.
- Evitar duplicação de validações.
- Diferenciar validações de interface das regras de negócio que deverão ser garantidas pelo backend.

## 11. Estilização e Design System

A identidade visual deverá ser centralizada e documentada.

As definições de cores, tipografia, espaçamentos, componentes e demais elementos visuais deverão seguir os documentos existentes em `docs/design/`.

Regras:

- Evitar cores espalhadas diretamente pelos componentes.
- Centralizar variáveis visuais.
- Manter consistência entre as funcionalidades.
- Criar componentes reutilizáveis quando necessário.
- Garantir responsividade para desktop, tablet e celular.
- Evitar dependência de bibliotecas visuais sem necessidade.

## 12. Backend Futuro

O backend será desenvolvido posteriormente utilizando ASP.NET Core / .NET 10.

Será adotada inicialmente uma API REST única, organizada por responsabilidades.

Não será utilizada arquitetura de microserviços neste momento.

### 12.1. Estrutura proposta

```text
backend/
├── WorkoutTracker.Api/
├── WorkoutTracker.Application/
├── WorkoutTracker.Domain/
├── WorkoutTracker.Infrastructure/
└── WorkoutTracker.Tests/
```

### 12.2. Responsabilidades

**WorkoutTracker.Api**

- Endpoints.
- Controllers ou Minimal APIs, conforme decisão futura.
- Autenticação.
- Autorização.
- Configurações HTTP.
- Middlewares.

**WorkoutTracker.Application**

- Casos de uso.
- Orquestração das operações.
- Validações de aplicação.
- Contratos necessários para execução dos casos de uso.

**WorkoutTracker.Domain**

- Entidades.
- Regras de negócio.
- Objetos de valor, quando necessários.
- Regras centrais do domínio.

**WorkoutTracker.Infrastructure**

- Entity Framework Core.
- Acesso ao PostgreSQL.
- Implementações de persistência.
- Integrações externas, quando necessárias.

**WorkoutTracker.Tests**

- Testes automatizados.
- Testes das regras de negócio.
- Testes de aplicação e integração, conforme necessidade.

A estrutura poderá ser refinada durante a implementação do backend.

## 13. Banco de Dados

O banco de dados futuro será PostgreSQL, utilizando Entity Framework Core e o provider Npgsql para persistência.

Regras gerais:

- Cada usuário deverá possuir seus próprios dados; grupos musculares e exercícios padrão podem ser compartilhados para consulta e uso, sem edição pelo usuário.
- As entidades deverão possuir identificadores.
- Os relacionamentos deverão respeitar as regras funcionais.
- As operações deverão respeitar o isolamento dos dados por usuário.
- A estrutura deverá evitar duplicação desnecessária.
- Exclusões deverão respeitar as regras definidas em cada funcionalidade.

O modelo físico do banco será documentado e definido em uma etapa específica do backend.

## 14. Autenticação e Segurança

A autenticação inicial será simulada no frontend.

No backend futuro, será utilizado ASP.NET Core Identity para gerenciamento de usuários e senhas.

Regras:

- Não armazenar senhas em texto puro.
- Proteger endpoints que exigem autenticação.
- Validar a identidade do usuário no backend.
- Garantir isolamento dos dados entre usuários.
- Utilizar HTTPS.
- Implementar gerenciamento seguro de sessão.
- Não confiar em identificadores de usuário enviados livremente pelo frontend.

As regras funcionais de autenticação deverão seguir `docs/funcionalidades/Autenticacao.md`.

## 15. Testes

O projeto deverá possuir testes automatizados conforme a evolução das funcionalidades.

No frontend, priorizar testes para:

- Serviços.
- Validações.
- Regras de negócio.
- Componentes com comportamentos relevantes.

No backend futuro, priorizar testes para:

- Regras de domínio.
- Casos de uso.
- Persistência.
- Autenticação e autorização.
- Isolamento dos dados.

Não será necessário criar uma estrutura complexa de testes antes da implementação das funcionalidades.

## 16. Responsividade

A aplicação deverá ser desenvolvida considerando diferentes tamanhos de tela.

Deverão ser contemplados:

- Desktop.
- Tablet.
- Celular.

A experiência de execução do treino deverá receber atenção especial, considerando a utilização durante a atividade física.

As definições visuais e de comportamento deverão seguir os documentos de Design.

## 17. Diretrizes para o GitHub Copilot

Durante a implementação, o GitHub Copilot deverá respeitar as seguintes diretrizes:

- Consultar a documentação funcional antes de implementar uma funcionalidade.
- Respeitar as regras de negócio documentadas.
- Consultar os documentos de Design antes de implementar as telas.
- Respeitar a arquitetura e organização de pastas.
- Evitar criar funcionalidades não especificadas.
- Não inventar regras de negócio.
- Não adicionar bibliotecas sem necessidade.
- Evitar duplicação de código.
- Priorizar soluções simples e de fácil manutenção.
- Utilizar os mocks durante a primeira etapa.
- Não implementar backend antes da definição dessa etapa.
- Não alterar decisões documentadas sem aprovação.
- Sempre que uma implementação alterar uma regra, comportamento ou decisão visual aprovada, atualizar o Markdown correspondente, incluindo navegação quando necessário, sem registrar sugestões como decisões aprovadas.

## 18. Evolução do Projeto

O desenvolvimento deverá ocorrer gradualmente.

### Etapa 1 — Frontend

- Estrutura inicial Angular.
- Identidade visual.
- Design System.
- Layout principal.
- Autenticação simulada.
- Funcionalidades com mocks.
- Histórico de execução, incluindo a consulta do histórico recente durante a execução do exercício.
- Navegação.
- Responsividade.

### Etapa 2 — Backend

- Estrutura ASP.NET Core .NET 10.
- Banco PostgreSQL.
- Entity Framework Core.
- Autenticação real.
- API REST.
- Integração com frontend.

### Etapa 3 — Evolução

- Ampliação do histórico de treinos.
- Evolução e indicadores.
- Cardio.
- Melhorias e novas funcionalidades.

As etapas poderão ser ajustadas conforme a evolução do produto.

A apresentação e o escopo de uma tela geral de histórico, assim como a etapa de entrega do minigráfico de evolução, ainda precisam ser definidos.

