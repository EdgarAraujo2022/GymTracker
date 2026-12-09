# Treinos

**Versão:** 1.0  
**Status:** Implementado no frontend e backend, integrado à API

## 1. Objetivo

Ainda não há referências visuais específicas para treinos na documentação atual.

Permitir que o usuário crie e organize os treinos pertencentes aos seus Grupos de Treino.

Cada treino deverá estar obrigatoriamente associado a um Grupo de Treino e poderá conter vários exercícios cadastrados previamente no catálogo.

O usuário poderá definir a ordem dos exercícios e configurar individualmente cada um, informando quantidade de séries, repetições, tempo de descanso, peso sugerido e observações.

Exemplos de treinos:

- Treino A — Peito.
- Treino B — Costas e Bíceps.
- Treino C — Pernas.

## 2. Conceito e organização

Um Treino representa uma divisão de exercícios dentro de um Grupo de Treino.

Exemplo:

**Grupo de Treino: Foco em Peito**

**Treino A — Peito**

| Ordem | Exercício | Séries | Repetições | Descanso |
|---:|---|---:|---|---:|
| 1 | Supino reto | 4 | 12 | 60 segundos |
| 2 | Supino inclinado | 3 | 10-12 | 60 segundos |
| 3 | Crucifixo | 3 | 12 | 45 segundos |

**Treino B — Costas e Bíceps**

| Ordem | Exercício | Séries | Repetições | Descanso |
|---:|---|---:|---|---:|
| 1 | Puxada frontal | 4 | 12 | 60 segundos |
| 2 | Remada baixa | 3 | 10-12 | 60 segundos |

Cada treino poderá possuir vários exercícios, e o mesmo exercício poderá ser utilizado em diferentes treinos.

## 3. Relacionamento entre os cadastros

A estrutura deverá respeitar os seguintes relacionamentos:

- Um Grupo de Treino poderá possuir vários treinos.
- Cada treino deverá pertencer obrigatoriamente a um único Grupo de Treino.
- Um treino poderá possuir vários exercícios.
- Um exercício poderá ser utilizado em diferentes treinos.
- Cada associação entre treino e exercício deverá possuir suas próprias configurações.

### 3.1. Relacionamento com o usuário

O treino não deverá possuir um campo `IdUsuario` próprio.

A propriedade do treino será determinada pelo Grupo de Treino ao qual ele pertence.

Treinos não são compartilhados entre usuários. Os exercícios associados ao treino também deverão pertencer ao proprietário do Grupo de Treino; a autorização definitiva será garantida no backend.

Relacionamento:

- Usuário → Grupo de Treino: 1:N.
- Grupo de Treino → Treino: 1:N.
- Treino → Exercícios: 1:N.

O sistema deverá validar o proprietário do Grupo de Treino antes de permitir visualizar, cadastrar, editar ou inativar seus treinos.

## 4. Funcionalidades e telas

### 4.1. Tela de Treinos

Deverá permitir visualizar, cadastrar e editar os treinos pertencentes a um Grupo de Treino.

O acesso à tela deverá acontecer a partir do Grupo de Treino selecionado.

A interface deverá apresentar os treinos em cards.

Cada card deverá apresentar:

- Nome do treino.
- Descrição, quando informada.
- Quantidade de exercícios.
- Tempo estimado do treino, quando calculável.
- Status (Ativo/Inativo).
- Ordem de apresentação.
- Ação para editar o treino.
- Ação para acessar e configurar os exercícios.

Deverá existir uma opção para cadastrar um novo treino.

A apresentação deverá ser responsiva, adaptando os cards para computadores, tablets e dispositivos móveis.

O tempo estimado soma 3 segundos por repetição, o descanso configurado entre séries de cada exercício e 1 minuto de troca entre exercícios. Para faixas como `10-12`, usa-se a média; o resultado é arredondado para cima em minutos. Treinos sem exercícios ou com repetições que não sejam um número positivo ou uma faixa crescente exibem estimativa indisponível. A estimativa não considera outros intervalos nem altera o tempo real da execução.

### 4.2. Cadastro e edição de Treino

O formulário deverá possuir os seguintes campos:

| Campo | Tipo | Obrigatório | Descrição |
|---|---|---|---|
| Id | Inteiro | Sim | Identificador gerado pelo sistema |
| IdGrupoTreino | Inteiro | Sim | Identificador do Grupo de Treino ao qual pertence |
| Nome | Texto (100) | Sim | Nome do treino, exemplo: Treino A |
| Descrição | Texto (500) | Não | Descrição ou objetivo do treino |
| Ordem | Inteiro | Sim | Ordem de apresentação dentro do Grupo de Treino |
| Status | Booleano | Sim | Indica se o treino está ativo ou inativo |

**Observações:**

- O identificador `Id` deverá ser gerado automaticamente.
- O `IdGrupoTreino` deverá ser preenchido a partir do Grupo de Treino em que o usuário está trabalhando.
- O Grupo de Treino não deverá ser escolhido por meio de um campo livre no formulário.
- Na edição, o Grupo de Treino original é preservado; não há operação de transferência entre grupos.
- O usuário não poderá associar um treino a um Grupo de Treino pertencente a outro usuário.
- Novos treinos deverão ser criados com status ativo.

### 4.3. Associação de exercícios ao treino

O usuário deverá conseguir adicionar exercícios existentes no catálogo para compor o treino.

A seleção deverá apresentar somente exercícios ativos.

Cada exercício adicionado deverá possuir configurações próprias, conforme a tabela:

| Campo | Tipo | Obrigatório | Descrição |
|---|---|---|---|
| Id | Inteiro | Sim | Identificador gerado pelo sistema |
| IdTreino | Inteiro | Sim | Identificador do treino |
| IdExercicio | Inteiro | Sim | Identificador do exercício selecionado |
| Ordem | Inteiro | Sim | Ordem de execução do exercício |
| Series | Inteiro | Sim | Quantidade de séries |
| Repeticoes | Texto (20) | Sim | Quantidade ou faixa de repetições |
| DescansoSegundos | Inteiro | Sim | Tempo de descanso em segundos |
| PesoSugerido | Decimal | Não | Peso de referência em kg, não negativo, com até duas casas decimais |
| Observacao | Texto (500) | Não | Orientações específicas para o exercício |

**Observação sobre repetições:**

O campo deverá aceitar valores fixos e faixas de repetições.

Exemplos:
- 8
- 10
- 12
- 10-12
- 12-15

O tempo de descanso deverá ser armazenado em segundos e apresentado de maneira amigável na interface.

Exemplos:
- 45 segundos.
- 60 segundos.
- 90 segundos.
- 120 segundos.

### 4.4. Interface de montagem do treino

A interface deverá facilitar a inclusão e organização dos exercícios.

O usuário deverá conseguir:

- Selecionar um exercício do catálogo.
- Adicionar o exercício ao treino.
- Informar quantidade de séries.
- Informar repetições.
- Informar tempo de descanso.
- Informar ou limpar o peso sugerido em kg.
- Adicionar uma observação.
- Alterar a ordem dos exercícios.
- Editar as configurações de um exercício.
- Remover um exercício da composição do treino.

A lista deverá apresentar os exercícios adicionados e suas respectivas configurações.
Cada exercício mostra sua imagem completa em uma área quadrada, ao lado do nome, descrição quando disponível e configurações. Quando não houver imagem, é usada a imagem padrão de exercício.

Na composição, o formulário de inclusão começa recolhido e pode ser aberto pelo botão `+`; ao configurar um exercício existente, ele é aberto automaticamente. Recolher o formulário preserva os campos preenchidos. Na inclusão, um filtro opcional de grupo muscular restringe as opções de exercícios ativos sem alterar os dados salvos; grupos pessoais e inativos são identificados. O mesmo filtro está disponível no primeiro exercício do cadastro de treino.

O usuário deverá conseguir visualizar claramente a sequência de exercícios que compõe o treino.

## 5. Regras e comportamentos

- Todo treino deverá estar associado a um Grupo de Treino.
- Um Grupo de Treino poderá possuir vários treinos.
- Cada treino deverá possuir um nome.
- O nome do treino não precisará ser único.
- Não deverá existir validação que impeça nomes repetidos.
- A descrição será opcional e deverá possuir no máximo 500 caracteres.
- Novos treinos deverão ser criados como ativos.
- A ordem dos treinos deverá ser configurável dentro do Grupo de Treino.
- Um treino poderá possuir vários exercícios.
- Um exercício poderá participar de diferentes treinos.
- As configurações de séries, repetições, descanso, peso sugerido e observações serão específicas de cada associação entre exercício e treino. O peso é opcional e não limita nem preenche a carga realizada.
- Somente exercícios ativos deverão estar disponíveis para novas associações.
- A ordem dos exercícios deverá ser configurável.
- A remoção de um exercício do treino não deverá excluir o exercício do catálogo.
- A inativação de um treino não deverá excluir seus exercícios associados.
- Não deverá existir exclusão física de treinos ou exercícios associados que possam ser necessários para preservar o histórico.
- O sistema deverá validar se o Grupo de Treino pertence ao usuário autenticado antes de permitir qualquer operação sobre seus treinos.

### 5.1. Edição e preservação das execuções

Editar nome, descrição, ordem ou composição altera o cadastro utilizado pelas próximas execuções, mas não reescreve execuções em andamento ou concluídas. Cada execução preserva o snapshot criado no início, incluindo seu planejamento e os resultados já salvos.

Exemplo: o usuário inicia um treino com quatro exercícios e depois inclui um quinto no cadastro:

- A execução já iniciada continua com os quatro exercícios originais. Seu progresso permanece baseado nas séries planejadas desses quatro; se estava em 100%, continua em 100%.
- O quinto exercício não é acrescentado como pendência dessa execução.
- Uma próxima execução usa a composição atualizada, com os cinco exercícios e novos registros de séries, sem herdar a conclusão da execução anterior. Os resultados antigos continuam consultáveis no histórico.
- Se o treino já estava concluído na Home, editar sua composição não desfaz a conclusão no ciclo atual nem altera as atividades anteriores do calendário.

A mesma preservação vale para remoção de associações e inativação do treino. O início, a retomada e a consulta de histórico seguem [Execução do Treino](./execucaoDoTreino.md).

## 6. Critérios de aceite

- [ ] Visualizar os treinos de um Grupo de Treino.
- [ ] Criar um novo treino.
- [ ] Editar um treino existente.
- [ ] Informar nome e descrição.
- [ ] Organizar a ordem dos treinos.
- [ ] Ativar e inativar treinos.
- [ ] Adicionar exercícios cadastrados ao treino.
- [ ] Configurar séries, repetições, descanso e observações.
- [ ] Alterar a ordem dos exercícios.
- [ ] Editar as configurações de um exercício associado.
- [ ] Remover um exercício da composição do treino sem excluir seu cadastro.
- [ ] Utilizar o mesmo exercício em diferentes treinos.
- [ ] Impedir a associação de exercícios inativos em novas inclusões.
- [ ] Respeitar o proprietário do Grupo de Treino.
- [ ] Exibir corretamente a interface em computadores, tablets e celulares.

## 7. Exemplos de dados da etapa inicial

Os exemplos abaixo orientaram os mocks iniciais. A implementação atual utiliza dados reais da API, sem importar registros demonstrativos para o banco.

Exemplo:

**Grupo de Treino: Foco em Peito**

**Treino A — Peito**

| Ordem | Exercício | Séries | Repetições | Descanso | Observação |
|---:|---|---:|---|---:|---|
| 1 | Supino reto | 4 | 12 | 60 segundos | Controlar a descida |
| 2 | Supino inclinado | 3 | 10-12 | 60 segundos | Manter execução controlada |
| 3 | Crucifixo | 3 | 12 | 45 segundos | Evitar movimentos bruscos |

**Treino B — Costas e Bíceps**

| Ordem | Exercício | Séries | Repetições | Descanso | Observação |
|---:|---|---:|---|---:|---|
| 1 | Puxada frontal | 4 | 12 | 60 segundos | Manter postura |
| 2 | Remada baixa | 3 | 10-12 | 60 segundos | Controlar o movimento |

Os dados simulados deverão demonstrar que um mesmo exercício pode ser utilizado em diferentes treinos, com configurações distintas.

## 8. Pontos pendentes de definição

Os itens abaixo deverão ser confirmados antes da implementação:

- Os treinos poderão ter nomes totalmente livres ou haverá uma identificação padrão como Treino A, B, C e D?
Reposta: 100% livres
- Séries, repetições e descanso deverão ser obrigatórios no momento de adicionar um exercício?
Resposta: Sim
- O usuário poderá adicionar o mesmo exercício mais de uma vez no mesmo treino?
Resposta: Não, vamos mostrar uma mensagem exercício já adicionado
- O usuário poderá duplicar um treino, incluindo seus exercícios e configurações?
Reposta: Vamos fazer isso como uma melhoria no futuro
- Deverá existir uma programação de dias da semana para cada treino ou essa organização ficará para uma funcionalidade futura?
Resposta: vai ficar para cada usuário, porque não vamos limitar

## 9. Implementação no backend

- Endpoints autenticados de criação e consulta: `POST /api/workouts`, `GET /api/workouts?workoutGroupId={id}` e `GET /api/workouts/{id}`. Todas as operações validam a propriedade pelo Grupo de Treino.
- A criação recebe grupo, nome, descrição, ordem e ao menos um exercício ativo próprio. O mesmo exercício não pode aparecer mais de uma vez na composição vigente, e as ordens dos exercícios devem ser únicas.
- `PUT /api/workouts/{id}` altera nome, descrição e ordem, sem alterar grupo ou proprietário.
- `PUT /api/workouts/{id}/active` recebe `isActive` para inativar ou reativar logicamente. A listagem padrão omite inativos; `includeInactive=true` os inclui. A consulta por ID permite consultar inativos próprios.
- `POST /api/workouts/{id}/exercises` inclui exercício ativo próprio; `PUT /api/workouts/{id}/exercises/{workoutExerciseId}` altera ordem, séries, repetições, descanso, peso sugerido e observação da associação. O identificador da rota é o da associação, não o do exercício do catálogo.
- `suggestedWeight` é opcional, em kg, de zero a 9999999999999999,99, com até duas casas decimais. Um valor nulo remove a sugestão; registros anteriores à inclusão do campo permanecem sem sugestão.
- Ordens e séries devem ser positivas; descanso aceita zero; repetições são obrigatórias e têm até 20 caracteres; observações têm até 500. Alterar para uma ordem ocupada retorna `409`; para trocar posições, deve-se utilizar temporariamente uma ordem livre.
- `DELETE /api/workouts/{id}/exercises/{workoutExerciseId}` remove logicamente apenas a associação. O registro e o exercício do catálogo permanecem no banco. É possível incluir novamente o mesmo exercício ou reutilizar a ordem com uma nova associação.
- Após remover o último exercício, o treino permanece consultável, mas iniciar uma nova execução retorna `409` até haver composição vigente.
- Treinos, associações ou exercícios inexistentes/de outro usuário retornam `404`. Novas inclusões de exercícios inativos ou duplicidades de exercício/ordem retornam `409`. Associações existentes continuam editáveis se o exercício do catálogo for inativado.
- Alterações são permitidas durante execuções em andamento: snapshots e resultados já registrados não são reescritos. A Home mostra a composição vigente e somente treinos ativos, preservando a conclusão no ciclo e o calendário.
- Não há exclusão física de treinos nem transferência entre grupos.

## 10. Integração no frontend

- O acesso ocorre pelo card do Grupo de Treino, em `/grupos-treino/:groupId/treinos`, sem misturar IDs demonstrativos e reais.
- O cadastro exige nome, ordem e a prescrição de um primeiro exercício ativo; os demais podem ser incluídos na composição após salvar.
- Edição de nome, descrição e ordem reutiliza o formulário de cadastro abaixo do card. Ativação/inativação usa uma ação separada.
- A montagem permite incluir exercícios ativos próprios, editar prescrições, incluindo peso sugerido opcional, e confirmar a remoção lógica de associações. O exercício do catálogo não é apagado.
- A listagem administrativa inclui inativos, enquanto a Home apresenta somente os disponíveis conforme o backend. A contagem do card do Grupo de Treino inclui todos os treinos cadastrados nesse grupo.
- Falhas de leitura ou gravação são apresentadas explicitamente; formulários são preservados quando a gravação falha. Não há sucesso antecipado ou fallback para mocks.
