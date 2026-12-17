# Execução do Treino
**Versão:** 1.0  
**Status:** Implementado no frontend e backend, integrado à API

## Referência

[Referências da execução](../Design/referencias/execucao/)

- Todos os arquivos
- Criar um padrao de cores e letras conforme as melhores praticas de UX

## 1. Objetivo

Permitir que o usuário execute um treino previamente cadastrado, acompanhe o progresso dos exercícios e registre os resultados reais de cada série.

Durante a execução, o sistema deverá controlar o tempo de início do treino, permitir o registro de carga e repetições, oferecer um cronômetro de descanso e apresentar o histórico recente de desempenho de cada exercício.

O objetivo é permitir que o usuário acompanhe sua evolução e tenha informações para decidir quando aumentar a carga ou ajustar os exercícios.

## 2. Tela do Treino

### 2.1. Identificação do treino

Ao acessar um treino, o sistema deverá apresentar:

- Nome do grupo de treino.
- Nome do treino, por exemplo: Treino A.
- Tempo estimado, usando a mesma regra dos cards de [Treinos](./treinos.md).
- Lista de exercícios cadastrados.
- Botão para começar o treino.

Com uma execução ativa, a estimativa usa o planejamento preservado nessa execução; ela representa a duração total estimada, não o tempo restante. Quando não é possível calculá-la, a tela informa que está indisponível.

### 2.2. Lista de exercícios

Cada exercício deverá ser apresentado em um card ou item visual contendo:

- Imagem do exercício.
- Nome do exercício.
- Descrição do exercício, quando disponível.
- Quantidade de séries e repetições sugeridas.
- Peso sugerido, quando informado.
- Indicador de situação, quando o treino já estiver em execução.

A imagem aparece inteira em uma área quadrada com borda, ao lado das informações; quando ausente, é usada a imagem padrão de exercício. Durante uma execução ativa, imagem e descrição são as preservadas no snapshot.

Exemplo:

| Exercício | Séries x Repetições |
|---|---|
| Supino reto | 3x10 |
| Supino inclinado | 4x12 |
| Crucifixo | 3x12 |
| Crossover | 3x15 |

### 2.3. Iniciar treino

O botão **Começar Treino** é a única ação que inicia uma nova execução, sem card ou diálogo de confirmação adicional. Antes do início, os exercícios ficam bloqueados para abertura e não exibem **Abrir exercício**, mas seu planejamento permanece visível. Durante o envio, as ações ficam desabilitadas, evitando requisições duplicadas; falhas são apresentadas sem navegar para a execução.

Ao clicar em **Começar Treino**, o sistema deverá:

- Criar um registro de execução do treino.
- Registrar a data e o horário de início.
- Marcar o treino como em execução.
- Disponibilizar a navegação para os detalhes dos exercícios.

Uma execução ativa permanece persistida até o usuário clicar em **Finalizar Treino**. Pode ser retomada após recarga e autenticação novamente.

O horário de início é registrado ao iniciar a execução com sucesso, não ao salvar a primeira série. Concluir todas as séries não finaliza o treino automaticamente.

Nos detalhes de um treino com execução ativa e na tela de execução em andamento, apresentar o horário de início no fuso local do navegador e o tempo decorrido, atualizado a cada segundo. O contador usa o início persistido pela API, inclusive após recarregar ou retomar a tela, no formato `mm:ss` (ou `hh:mm:ss` a partir de uma hora). Ele é apenas visual e não altera os registros da execução.

### 2.4. Acesso aos exercícios

Ao clicar em um exercício da lista, o usuário será direcionado para a tela de execução daquele exercício.

Essa navegação só fica disponível quando já existe uma execução ativa. Clicar em um exercício nunca inicia o treino automaticamente. Ao retomar uma execução em andamento, não há confirmação nem alteração do horário de início.

Nos detalhes, cada exercício também oferece **Ver histórico**, independentemente de o treino estar iniciado. Essa ação abre os registros anteriores no próprio card, em modo somente leitura, sem criar execução ou registrar horário de início. **Ocultar histórico** recolhe a consulta.

A tela deverá apresentar as informações do exercício e permitir registrar cada série realizada.

---

## 3. Tela de Execução do Exercício

### 3.1. Identificação do exercício

No início da tela, apresentar:

- Imagem do exercício.
- Nome do exercício.
- Séries e repetições sugeridas.
- Peso sugerido em kg, quando informado.
- Informações de progresso da execução.

Exemplo:

**Supino reto**

Sugerido: 3 séries de 10 repetições.

### 3.2. Acompanhamento das séries

O sistema deverá apresentar visualmente o progresso das séries realizadas.

Exemplo para um exercício configurado com 3 séries:

- 0/3 — nenhuma série realizada.
- 1/3 — primeira série concluída.
- 2/3 — segunda série concluída.
- 3/3 — todas as séries concluídas.

Cada série concluída deverá receber um destaque visual na cor verde.

Ao completar todas as séries planejadas, o exercício recebe um ✓ com fundo verde na lista e o selo **Exercício concluído** no título. A tela avança automaticamente para o próximo exercício pendente na ordem do treino, voltando aos anteriores se algum tiver ficado incompleto. Editar uma série ou registrar série extra em exercício já concluído não provoca o avanço. Se não houver pendentes, a tela permanece no exercício atual e o treino só termina em **Finalizar Treino**.

Cada série registrada, inclusive extra, mostra no canto superior direito sua comparação com o planejado no snapshot: **▲ Acima**, **✓ No alvo** ou **▼ Abaixo**.

- Carga e repetições são comparadas separadamente; qualquer valor dentro da faixa de repetições (por exemplo, `8-12`) está no alvo.
- Se só uma delas difere, ou ambas diferem no mesmo sentido, essa diferença define a marcação.
- Se uma subiu e a outra caiu, compara-se a carga máxima estimada (`carga × (1 + repetições / 30)`), com tolerância de 2,5% para considerar no alvo.
- Sem peso sugerido, comparam-se apenas as repetições. Se as repetições planejadas forem texto livre, não há marcação.
- A marcação é calculada na tela, não é gravada e não altera a conclusão da série.

O usuário deverá conseguir identificar rapidamente quantas séries já foram realizadas e quantas ainda faltam.

### 3.3. Cronômetro de descanso

A tela deverá disponibilizar um cronômetro visual para controlar o intervalo entre as séries.

O cronômetro deverá ser apresentado como uma barra horizontal com o tempo restante visível e uma animação de contagem regressiva.

Exemplo:

- Tempo configurado: 60 segundos.
- Início da contagem: 60.
- Contagem regressiva: 59, 58, 57...
- Ao finalizar: indicar visualmente que o descanso terminou.

O cronômetro deverá iniciar no intervalo configurado para o exercício e atualizar a barra e o tempo restante a cada segundo até zero.

O descanso inicia automaticamente após o usuário salvar a carga e as repetições de uma série. O intervalo usa o tempo de descanso configurado para o exercício.

Durante o treino em andamento, o cronômetro permanece fixo no topo da tela ao rolar a página.

O cronômetro emite sons distintos ao iniciar o descanso, em cada um dos últimos 5 segundos e ao chegar a zero. Os sons dependem de o navegador estar aberto e com o áudio liberado por um toque ou clique na página.

---

## 4. Registro da Série Realizada

### 4.1. Informações do registro

Na parte inferior da tela, disponibilizar os campos para registrar o resultado real da série:

| Campo | Tipo | Obrigatório |
|---|---|---|
| Carga (kg) | Numérico decimal | Sim |
| Repetições realizadas | Numérico inteiro | Sim |
| Observação | Texto | Não |

O usuário deverá informar a carga utilizada e a quantidade de repetições efetivamente realizadas.

### 4.2. Diferença entre o planejado e o realizado

O sistema deverá permitir que o usuário registre resultados diferentes da configuração original do exercício.

Exemplo:

**Planejado:**
- 4 séries de 10 repetições.

**Realizado:**
- 5 séries de 12 repetições.
- Carga utilizada: 80 kg.

O registro deverá preservar o resultado real, sem alterar automaticamente a configuração original do exercício.

O peso sugerido é apenas uma referência opcional: a carga realizada pode ser maior ou menor. O campo de carga de uma nova série começa vazio; editar uma série salva mostra sua carga registrada.

Essa informação será importante para acompanhar a evolução e avaliar a possibilidade de aumentar a carga nos próximos treinos.

### 4.3. Observações

O usuário poderá adicionar comentários relacionados à série realizada.

Exemplos:
- Consegui realizar com facilidade.
- Últimas repetições foram difíceis.
- Aumentar carga no próximo treino.
- Senti dificuldade na execução.

A observação deverá ficar associada ao registro correspondente.

### 4.4. Salvamento, retomada e finalização

- Cada série salva com sucesso já é persistida no banco, com carga, repetições, horário e observação. Não é necessário finalizar o treino para gravar esses dados.
- Sair da tela ou recarregar não apaga as séries salvas. A execução permanece em andamento e pode ser retomada após autenticação.
- Campos apenas preenchidos, sem clicar em **Salvar série**, e séries extras ainda em rascunho não são registros persistidos.
- Uma série salva pode ser editada ou excluída enquanto a execução estiver em andamento. A exclusão pede confirmação, é definitiva e não renumera as demais: a série planejada volta a ficar pendente. O progresso é recalculado e o descanso passa a considerar a última série restante. Após a finalização, as séries são somente leitura; o treino inteiro pode ser excluído do histórico pelo [calendário da Home](homeTreino.md#exclusão-de-registros).
- Enquanto a execução estiver em andamento, suas séries ficam na própria execução e não entram na consulta de histórico de resultados anteriores.
- Ao confirmar **Finalizar Treino**, a execução passa a concluída: suas séries salvas ficam disponíveis no histórico, e a conclusão alimenta a Home e o calendário.
- Após finalizar, a Home mostra a [estimativa de calorias](estimativaCalorias.md) do treino, também disponível ao consultar a execução concluída.
- Finalizar não cria resultados para séries não realizadas nem salva automaticamente campos em edição. O progresso pode ficar abaixo de 100%, mesmo com a execução concluída.

---

## 5. Histórico do Exercício

Durante a execução, a tela deverá apresentar o histórico recente daquele exercício.

O mesmo histórico está disponível antes de iniciar, pela ação **Ver histórico** nos detalhes do treino. A consulta utiliza a API autenticada e contém somente séries de execuções concluídas, em ordem da mais recente para a mais antiga. Apresenta estados de carregamento, ausência de registros e falha com opção de tentar novamente.

O objetivo é permitir que o usuário consulte os resultados anteriores sem precisar sair da execução atual.

### 5.1. Informações apresentadas

Para cada execução anterior, apresentar:

- Dia da semana.
- Data do treino.
- Número da série.
- Carga utilizada.
- Quantidade de repetições.
- Horário do registro.
- Observação, quando existir.

### 5.2. Exemplo visual

**Segunda-feira — 16/11/2026**

| Série | Resultado | Horário |
|---|---|---|
| #1 | 70 kg × 10 repetições | 08:00 |
| #2 | 75 kg × 10 repetições | 08:03 |
| #3 | 80 kg × 10 repetições | 08:06 |

Observação: aumentar a carga no próximo treino.

O histórico deverá permitir visualizar os resultados das execuções anteriores daquele exercício, priorizando os registros mais recentes.

Os registros deverão permanecer disponíveis mesmo que a configuração do exercício no treino seja alterada futuramente.

---

## 6. Regras de Negócio

1. A execução deverá estar vinculada a um treino previamente cadastrado.
2. Cada execução deverá possuir data e horário de início.
3. O sistema deverá registrar os resultados reais, independentemente das configurações sugeridas.
4. O registro de uma série deverá armazenar carga, repetições, horário e observação.
5. A quantidade de séries realizadas poderá ser diferente da quantidade sugerida.
6. O histórico deverá ser específico para cada exercício.
7. O histórico não deverá ser apagado quando o exercício for removido de um treino ou quando sua configuração for alterada.
8. A conclusão de uma série deverá atualizar o indicador visual de progresso.
9. O cronômetro deverá permitir acompanhar o intervalo de descanso entre as séries.
10. Os registros de execução deverão ser preservados para consulta da evolução.

---

## 7. Estrutura conceitual dos dados

A estrutura abaixo representa uma proposta inicial, ainda sujeita à definição técnica na etapa de backend.

### ExecuçãoTreino

| Campo | Tipo | Descrição |
|---|---|---|
| Id | int | Identificador da execução |
| IdTreino | int | Treino executado |
| DataInicio | datetime | Data e horário de início |
| DataFim | datetime? | Data e horário de encerramento |
| Status | int | Situação da execução |

A data e o horário de encerramento persistidos da execução concluída alimentam a informação de conclusão apresentada na Home.

### ExecuçãoExercicio

| Campo | Tipo | Descrição |
|---|---|---|
| Id | int | Identificador |
| IdExecucaoTreino | int | Execução à qual pertence |
| IdExercicio | int | Exercício executado |
| IdTreinoExercicio | int | Associação original com o treino |

### ExecuçãoSerie

| Campo | Tipo | Descrição |
|---|---|---|
| Id | int | Identificador |
| IdExecucaoExercicio | int | Exercício da execução |
| NumeroSerie | int | Número da série |
| Carga | decimal | Carga utilizada em kg |
| Repeticoes | int | Repetições realizadas |
| DataHoraRegistro | datetime | Horário do registro |
| Observacao | varchar(500) | Comentário opcional |

---

## 8. Critérios de Aceite

- [x] O usuário consegue acessar um treino e visualizar seus exercícios.
- [x] O usuário consegue iniciar uma execução.
- [x] O sistema registra a data e o horário de início.
- [x] O usuário consegue acessar a tela de execução de um exercício.
- [x] O sistema apresenta o progresso das séries.
- [x] O usuário consegue registrar carga e repetições realizadas.
- [x] O usuário consegue adicionar uma observação.
- [x] O sistema permite registrar uma quantidade diferente de séries e repetições da planejada.
- [x] O cronômetro apresenta uma contagem regressiva visual.
- [x] O usuário consegue consultar o histórico anterior do exercício.
- [x] O usuário consegue consultar o histórico nos detalhes antes de iniciar, sem criar execução.
- [x] Somente **Começar Treino** inicia uma nova execução; abrir o histórico não inicia o treino.
- [x] Séries salvas podem ser retomadas antes da finalização e entram no histórico somente após a conclusão.
- [x] O histórico apresenta carga, repetições, horário e observações.
- [x] Os registros anteriores são preservados.

---

## 9. Pontos para revisão futura

Os pontos abaixo não impedem a evolução da especificação inicial e serão definidos em uma revisão geral:

- Como retomar um treino interrompido.
Resposta: A execução e as séries salvas permanecem no backend. Após recarga ou novo login, o usuário pode retomar a execução ativa, sem alterar o horário de início.
- Como finalizar ou cancelar uma execução.
Resposta: **Finalizar Treino** já está disponível e solicita confirmação. Cancelamento de execução permanece sem definição e não está disponível.
- Se será possível pausar o treino.
Resposta: Não nesse momento
- Como tratar séries não realizadas.
Resposta: Vamos diminuir a porcentagem do treino, exemplo com todos 100% se fizer metade ficaria 50%
- Se o descanso será configurável por exercício ou por série.
Resposta: Por exercício
- Se o cronômetro poderá ser iniciado, pausado ou encerrado manualmente.
Resposta: Inicia automaticamente quando o usuário salva a série com carga e repetições. Pausa e início manual não são disponibilizados.
- Como tratar exercícios com configurações diferentes durante a execução.
Resposta: Um exercicio só vai poder ter um tempo, para o treino definido.
- Como apresentar a evolução de carga em gráficos.
Resposta: Um mini grafico de linha subindo ou descendo 
- Definir em qual entrega o minigráfico de evolução estará disponível.
- Como tratar mais de uma execução do mesmo treino no mesmo dia.
Resposta: vai aparecer dois treino no historico
- Como lidar com alterações no cadastro original após o início de uma execução.
Resposta: O backend permite editar a composição e os dados cadastrais ou inativar o treino durante uma execução. O snapshot criado no início preserva o planejamento da execução em andamento e das anteriores; somente novas execuções usam a composição atualizada.

## 10. Implementação no frontend

- A Home abre os detalhes pelo ID do treino ou retoma uma execução ativa pelo seu ID. Os detalhes mostram grupo, exercícios, imagem, descrição, séries, repetições, descanso e observações disponíveis.
- Ao iniciar, a execução guarda uma cópia do planejamento. Resultados de séries não alteram a configuração original.
- Séries planejadas são registradas individualmente. É possível adicionar séries extras; finalizar com séries pendentes mantém o progresso abaixo de 100%.
- O descanso inicia automaticamente ao salvar uma série. A contagem usa o horário de registro da última série persistida e o descanso previsto no snapshot; a assinatura de atualização da tela é encerrada ao sair dela.
- A tela de execução mostra a barra regressiva do descanso no topo. O percentual de conclusão das séries do treino aparece na tela de detalhes.
- Antes do início, os detalhes mostram o planejamento, mas bloqueiam a abertura dos exercícios. **Começar Treino** inicia a execução explicitamente; não há início automático ao clicar em um exercício nem card adicional de confirmação.
- Com uma execução ativa, cada exercício pode ser aberto diretamente; **Continuar Treino** abre o próximo exercício com séries pendentes.
- A execução e as séries são consultadas e persistidas na API, sem armazenamento demonstrativo em `sessionStorage`. A recarga restaura os dados pelo ID da execução.
- Enquanto há execução ativa, os detalhes mostram seu planejamento original e seu progresso, não a composição atualizada do cadastro. IDs de associações do treino e de exercícios do snapshot não são intercambiáveis.
- Enquanto a série é salva, o botão fica desativado e mostra **Salvando...**, evitando envio repetido.
- Registrar/editar uma série só atualiza a tela após confirmação da API; falhas preservam os campos e são exibidas também na própria série, assim como as de exclusão. Séries extras são rascunhos locais até o salvamento.
- O descanso é visual e sonoro, reconstruído pelo horário da última série persistida e o intervalo do respectivo snapshot. Finalizar não depende de concluir todas as séries.
- O histórico consulta séries de execuções concluídas, ordenadas das mais recentes para as mais antigas. Falhas de histórico são diferenciadas de uma consulta sem resultados.
- **Ver histórico** abre os resultados anteriores no próprio card dos detalhes, inclusive antes do início; **Ocultar histórico** recolhe a consulta. O componente de apresentação é compartilhado com a execução e não oferece edição dos resultados históricos.
- Execuções concluídas abertas pelo calendário são somente leitura. Cancelamento e uma tela geral de histórico permanecem fora deste escopo.

## 11. Implementação inicial no backend

- Endpoints autenticados: `POST /api/workout-executions`, `GET /api/workout-executions/{id}`, `PUT` e `DELETE /api/workout-executions/{id}/exercises/{executionExerciseId}/sets/{number}` e `POST /api/workout-executions/{id}/finish`.
- O início copia nome do treino e grupo, nome/descrição/imagem do exercício e séries, repetições, descanso, peso sugerido e observação planejados. Alterações posteriores nos cadastros não reescrevem execuções já criadas. Execuções anteriores à inclusão do peso permanecem sem essa sugestão.
- Imagens pessoais são versionadas no armazenamento privado; sua substituição ou remoção no cadastro não altera a imagem preservada no snapshot. O acesso continua restrito ao proprietário.
- Uma série pode ser registrada ou atualizada pelo número dentro do exercício da execução. É permitido exceder a quantidade planejada; registros reais não alteram o treino.
- Requisições de série e finalização exigem execução em andamento. Execuções finalizadas não aceitam novas alterações; uma segunda finalização retorna conflito.
- É permitido repetir o treino no mesmo dia, mas uma segunda execução não pode começar enquanto houver outra execução ativa do mesmo treino. A gravação usa transação/locks e índice único parcial para proteger concorrência.
- A execução ativa continua consultável para retomada, mas iniciar outra execução do mesmo treino retorna conflito até a atual ser finalizada.
- `GET /api/workouts/{id}/active-execution` consulta a execução ativa de um treino próprio, inclusive inativo; retorna `204` se não houver execução ativa e `404` para treino inexistente/de outro usuário.
- `GET /api/exercises/{id}/history` retorna séries de execuções concluídas do exercício próprio, em ordem decrescente de registro. Exercícios próprios inativos continuam consultáveis; inexistentes/de outro usuário retornam `404`. A consulta não remove nem altera registros históricos.
- O backend não controla o cronômetro visual de descanso. Registra apenas os resultados e horários reais das séries; não inicia temporizadores nem processos em background.
- A sessão continua sujeita à regra geral de 120 minutos de inatividade. Não foi implementada exceção ou prorrogação automática durante o treino, conforme pendência em `autenticacao.md`.
- Os endpoints utilizam o cadastro de Treinos, que também permite edição, ativação/inativação e manutenção lógica da composição. Associações removidas não entram em novos snapshots; execuções existentes continuam consultáveis, registráveis e finalizáveis mesmo após a inativação do treino ou remoção de suas associações.