# Início — Meu Treino

**Versão:** 1.0  
**Status:** Implementado no frontend e backend, integrado à API

## Referência

![Referência da Home](../Design/referencias/home/Treino_Home.png)
![Referência da Home](../Design/referencias/home/Treino_Home_2.png)

## 1. Objetivo

Disponibilizar uma tela inicial para que o usuário consiga visualizar rapidamente sua rotina de treinamento, identificar seu progresso e consultar os dias em que realizou atividades físicas.

A tela deverá apresentar uma experiência visual agradável, intuitiva e de fácil utilização, priorizando as informações mais importantes para o acompanhamento dos treinos.

## 2. Organização da tela

A Home deverá apresentar um cabeçalho com o símbolo WT, nome da aplicação, saudação com o nome do usuário autenticado, mensagem de boas-vindas e acesso ao menu lateral.

A tela inicial deverá ser organizada em quatro áreas principais:

1. Grupo de Treino atual.
2. Sequência de treinos.
3. Calendário de atividades.
4. Evolução de peso e medidas.

## 3. Grupo de Treino atual

Deverá apresentar qual Grupo de Treino o usuário está utilizando atualmente.

Informações apresentadas:

- Nome do Grupo de Treino.
- Descrição, quando disponível.
- Quantidade de treinos cadastrados.
- Identificação visual de que aquele é o grupo atual.

Deverá existir uma opção para trocar o Grupo de Treino atual.

As ações administrativas ficam em ícones discretos no cabeçalho desta área: **Administrar treinos** abre o cadastro de treinos do grupo atual, e **Trocar grupo de treino** apresenta o painel de troca. Os ícones possuem identificação acessível e descrição ao passar o mouse.

### 3.1. Troca de Grupo de Treino

Ao selecionar a opção de troca, o sistema deverá apresentar os grupos de treino ativos cadastrados pelo usuário.

O usuário poderá selecionar outro grupo para utilizar.

O seletor permanece recolhido por padrão. A escolha de outro grupo não altera a rotina imediatamente: é necessário clicar em **Aplicar**. **Cancelar** fecha o painel sem salvar. Durante a gravação, os controles ficam desabilitados; o painel fecha apenas após confirmação da API. Em caso de falha, a seleção é preservada e o erro é apresentado para nova tentativa.

O grupo atual não aparece entre as alternativas de troca. Quando não houver outro grupo ativo, o painel informa essa condição, sem apresentar um seletor sem opções. Nesse estado, **Cancelar** fica abaixo da mensagem, alinhado à esquerda.

Após a seleção:

- O grupo escolhido passará a ser o Grupo de Treino atual.
- A sequência de treinos deverá ser atualizada de acordo com o grupo selecionado.
- O calendário deverá continuar apresentando o histórico de atividades do usuário, independentemente do grupo selecionado.

A seleção deverá respeitar as regras de [Grupos de Treino](./gruposTreino.md).

## 4. Sequência de treinos

Deverá apresentar visualmente os treinos pertencentes ao Grupo de Treino atual, permitindo identificar quais já foram concluídos e quais ainda estão pendentes.

A apresentação deverá utilizar cards ou elementos visuais compactos.

### 4.1. Quantidade de treinos apresentados

A tela inicial deverá apresentar no máximo cinco treinos simultaneamente.

A apresentação deverá priorizar:

- Os treinos já concluídos mais recentemente dentro da sequência.
- Os próximos treinos que ainda não foram concluídos.

Exemplo:

O Grupo de Treino possui dez treinos cadastrados.

O usuário já concluiu os três primeiros.

A tela deverá apresentar:

| Treino | Situação | Identificação visual |
|---|---|---|
| Treino A | Concluído | Verde |
| Treino B | Concluído | Verde |
| Treino C | Concluído | Verde |
| Treino D | Pendente | Vermelho |
| Treino E | Pendente | Vermelho |

Os demais treinos não deverão ser apresentados inicialmente no quadro.

### 4.2. Identificação dos estados

Os treinos deverão possuir uma identificação visual de acordo com sua situação:

- **Concluído:** utilizar identificação verde.
- **Pendente:** utilizar identificação vermelha.
- **Em andamento:** utilizar destaque âmbar quando existir uma execução ativa.

Abaixo da indicação de concluído, apresentar a data e o horário da conclusão. Quando houver mais de uma execução do mesmo treino no ciclo atual, apresentar a conclusão mais recente. Treinos pendentes não deverão apresentar data ou horário de conclusão.

A identificação deverá ser clara, podendo utilizar cores, ícones e textos para facilitar a compreensão.

O treino só passa a concluído após a finalização explícita da execução. Ter 100% das séries registradas não encerra a execução automaticamente. Por outro lado, finalizar com séries pendentes conclui a execução sem transformar as séries não realizadas em resultados.

### 4.3. Interação com os treinos

Os cards deverão permitir interação.

Sem execução ativa, clicar em um treino abre seus detalhes. Quando houver uma execução em andamento, o card permite retomá-la diretamente pelo ID da execução.

Nos detalhes, o usuário poderá conferir o planejamento e consultar o histórico de cada exercício sem iniciar. Somente **Começar Treino** cria uma nova execução. A abertura dos exercícios fica bloqueada até haver execução ativa; depois disso, é possível selecionar um exercício específico ou usar **Continuar Treino** para abrir o próximo com séries pendentes.

Quando um treino estiver concluído, seu card também apresenta **Refazer treino**. Essa opção abre os detalhes para iniciar uma nova execução do mesmo treino; a execução concluída e seus resultados permanecem no histórico. Treinos pendentes ou em andamento não apresentam essa opção.

### 4.4. Reinício do ciclo de treino

Há duas ações manuais, ambas indisponíveis enquanto houver execução em andamento no grupo:

- **Iniciar próximo ciclo:** aparece quando todos os treinos ativos foram concluídos no ciclo. O número aumenta, por exemplo, de Ciclo 1 para Ciclo 2.
- **Resetar ciclo:** recomeça do zero, no Ciclo 1. Aparece quando ao menos um treino ativo foi concluído no ciclo ou quando o grupo já passou do Ciclo 1. Pede confirmação.

Nas duas ações:

- Os treinos passam a pendentes, sem excluir seus cadastros, exercícios ou prescrições.
- Execuções anteriores, séries, cargas, repetições e observações salvas permanecem no histórico.
- As atividades concluídas continuam no calendário, nas datas originais; o calendário não é limitado ao ciclo atual.
- Novas execuções recebem novos registros de séries, sem reaproveitar os resultados como séries realizadas no novo ciclo.

Reiniciar o ciclo não equivale a limpar ou excluir os dados anteriores. Editar um treino também não reinicia seu ciclo nem desfaz sua conclusão já registrada.

## 5. Calendário de atividades

A tela inicial deverá apresentar um calendário mensal para que o usuário consiga visualizar os dias em que realizou atividades físicas.

O calendário deverá apresentar os dias do mês e destacar visualmente as datas que possuem registros de atividades.

### 5.1. Identificação dos dias treinados

Os dias em que o usuário realizou atividades deverão receber uma identificação visual diferenciada.

Exemplo:

- Dias com atividades registradas: destaque verde.
- Dias sem atividades registradas: apresentação padrão do calendário.

O calendário deverá considerar os registros reais de execução das atividades.

Não deverá marcar como realizado um treino apenas porque ele está cadastrado, planejado ou possui séries salvas em uma execução ainda em andamento. A atividade aparece no calendário após a finalização da execução.

### 5.2. Navegação do calendário

Deverá permitir navegar entre os meses anteriores e posteriores.

O usuário deverá conseguir consultar seu histórico de atividades por mês.

O calendário deverá considerar corretamente a quantidade de dias de cada mês e a organização dos dias da semana.

### 5.3. Origem das informações

As informações do calendário deverão ser obtidas a partir dos registros de execução das atividades.

São considerados os registros concluídos de musculação e cardio. O calendário identifica os tipos por cores e por texto; ao selecionar uma data, cada atividade abre seus próprios detalhes. IDs de tipos diferentes não identificam a mesma atividade.

O acesso **Iniciar ou registrar cardio** fica no cabeçalho da Home, inclusive após finalizar um treino e voltar a ela. Também pode ser usado em dias sem musculação. A atividade permite escolher um exercício ativo do grupo padrão Cardio, iniciar um cronômetro ou informar manualmente a duração. Distância em quilômetros e observação são opcionais.

O cronômetro continua ao sair da tela, pode ser pausado e retomado e fica salvo no servidor. Existe no máximo um cardio em andamento por usuário. É possível descartá-lo mediante confirmação, sem adicioná-lo ao calendário. Só a finalização adiciona a atividade ao calendário; o registro manual usa o instante atual do servidor. O cardio não altera o ciclo de treinos. Nome e imagem são preservados na execução para consulta posterior.

#### Exclusão de registros

Ao selecionar um dia, cada atividade apresenta uma lixeira. A exclusão pede confirmação, é definitiva e remove a atividade do histórico e do calendário; em treinos, remove também as séries registradas.

- O treino concluído no ciclo atual volta a ficar pendente. Se houver outra conclusão do mesmo treino no ciclo, ele continua concluído, com a data da conclusão restante.
- Excluir um registro de ciclo anterior não altera o ciclo atual. Excluir cardio não altera treinos.
- Somente atividades finalizadas podem ser excluídas por essa ação.

### 5.4. Evolução de peso e medidas

Abaixo dos treinos e do calendário, em toda a largura da página, o painel apresenta o gráfico da medida selecionada e um resumo das demais, em abas de peso e medidas e de composição corporal. A segunda permite comparar dois exames de bioimpedância. As regras estão em [Peso e Medidas Corporais](medidasCorporais.md).

### 5.5. Resumo do treino finalizado

Ao finalizar um treino, a Home mostra no topo um resumo com a [estimativa de calorias](estimativaCalorias.md). O resumo pode ser fechado e não reaparece ao recarregar.

## 6. Regras e comportamentos

- A tela inicial deverá apresentar o Grupo de Treino atual do usuário.
- Somente grupos ativos poderão ser selecionados como grupo atual.
- A troca de grupo deverá atualizar a sequência de treinos apresentada.
- A sequência deverá respeitar a organização dos treinos cadastrados no grupo.
- A tela deverá apresentar no máximo cinco treinos no quadro de sequência.
- Os treinos concluídos deverão ser identificados em verde.
- Os treinos pendentes deverão ser identificados em vermelho.
- A conclusão de um treino deverá ser determinada pelos registros de execução, e não apenas pela existência do cadastro.
- O calendário deverá destacar os dias em que existirem atividades efetivamente registradas.
- O calendário deverá apresentar o histórico independentemente do Grupo de Treino atualmente selecionado.
- A interface deverá ser responsiva e adequada à utilização em dispositivos móveis.

## 7. Critérios de aceite

- [x] Visualizar o Grupo de Treino atual.
- [x] Visualizar a descrição e a quantidade de treinos do grupo.
- [x] Acessar a opção de troca de Grupo de Treino.
- [x] Visualizar os grupos ativos disponíveis.
- [x] Selecionar outro Grupo de Treino.
- [x] Atualizar a sequência após a troca de grupo.
- [x] Visualizar até cinco treinos na sequência.
- [x] Identificar treinos concluídos em verde.
- [x] Visualizar a data e o horário da conclusão nos treinos concluídos.
- [x] Identificar treinos pendentes em vermelho.
- [x] Acessar a tela de detalhes ao clicar em um treino.
- [x] Refazer um treino concluído sem apagar a execução anterior nem seus resultados do histórico.
- [x] Visualizar o calendário mensal.
- [x] Identificar os dias com atividades registradas.
- [x] Navegar entre os meses.
- [x] Excluir um registro do histórico mediante confirmação, devolvendo o treino a pendente.
- [x] Resetar o ciclo antes de concluir todos os treinos, mediante confirmação.
- [x] Manter o histórico de atividades ao trocar o Grupo de Treino.
- [x] Visualizar a evolução do peso, das medidas e da composição corporal abaixo dos treinos e do calendário.
- [x] Exibir corretamente a interface em computadores, tablets e celulares.

## 8. Referências da etapa inicial com mocks

Os exemplos abaixo orientaram a primeira implementação do frontend com dados simulados; não descrevem a fonte atual de dados.

Exemplo de Grupo de Treino atual:

**Grupo: Emagrecimento**

Quantidade de treinos: 10.

Sequência apresentada:

| Treino | Situação |
|---|---|
| Treino A | Concluído |
| Treino B | Concluído |
| Treino C | Concluído |
| Treino D | Pendente |
| Treino E | Pendente |

Exemplo de calendário:

O calendário deverá apresentar alguns dias do mês com registros de atividades, utilizando destaque visual para indicar os dias treinados.

Os dados simulados da etapa inicial representavam datas de execução para validar a apresentação dos estados e a navegação entre os meses.

Os exemplos simulados desta seção são referências da etapa inicial e não são mais utilizados em produção. A Home consulta os cadastros, ciclos e execuções reais da API. Dados demonstrativos antigos de `sessionStorage` não são lidos nem importados.

Os cards de treino abrem os detalhes ou retomam uma execução ativa pelo seu ID. As execuções e séries são persistidas no backend, não na sessão do navegador; podem ser retomadas após recarga ou novo login. Execuções concluídas atualizam a sequência e o calendário.

## 10. Implementação do fluxo de treino

- A Home navega para os detalhes pelo identificador do treino e apresenta os estados pendente, em andamento e concluído.
- Com execução ativa, os detalhes apresentam o percentual das séries planejadas já realizadas e permitem abrir os exercícios. Antes do início, apenas a consulta do planejamento e do histórico está disponível.
- A sequência, as conclusões e a disponibilidade para reiniciar o ciclo são fornecidas pelo backend, sem recalcular a janela da sequência no cliente.
- A seleção de grupo é persistida pela API e o calendário é recarregado ao navegar entre meses. Para respeitar os limites mensais atuais do backend, dias e horários do calendário são identificados explicitamente como UTC.
- O card em andamento retoma a execução pelo ID real. O calendário permite abrir execuções concluídas para consulta, inclusive após alterações ou inativação do treino.
- O card concluído apresenta **Refazer treino**, que abre os detalhes com a ação **Refazer Treino** para iniciar uma nova execução sem alterar a anterior.
- A persistência é feita pelo backend; falhas de consulta e gravação são sinalizadas com opção de tentar novamente. Não há fallback para dados fictícios.

## 9. Decisões discutidas e pontos de evolução

- Quando o usuário concluir os dez treinos do grupo, a sequência deverá reiniciar automaticamente no Treino A ou aguardar uma ação do usuário?
Resposta: O reinício é manual, por **Iniciar próximo ciclo** ou **Resetar ciclo**, conforme a seção 4.4, preservando cadastros, execuções, histórico e calendário.
- Um treino poderá ser realizado mais de uma vez no mesmo dia?
Resposta: Pode sim
- Se o usuário trocar de Grupo de Treino e voltar para um anterior, deverá continuar de onde parou?
Resposta: Sim
- O calendário deverá destacar separadamente musculação e cardio ou utilizar a mesma identificação visual?
Resposta: 1 calendario só, o que podemos e tentar diferenciar por cor
- Ao clicar em um dia do calendário, deverá ser apresentada a lista de atividades realizadas naquela data?
Resposta: Sim, pode destacar com as cores

## 11. Implementação inicial no backend

- `GET /api/home?month={m}&year={a}` retorna o grupo atual do usuário autenticado, até cinco treinos ativos e as execuções de treino e cardio finalizadas no mês, identificadas por tipo.
- A situação concluída dos treinos considera somente execuções finalizadas no ciclo atual do grupo; a resposta também informa eventual execução em andamento para permitir retomada. O calendário mantém o histórico independentemente do grupo atual.
- `POST /api/home/workout-groups/{id}/cycle/next` avança o ciclo quando todos os treinos ativos foram concluídos. `POST /api/home/workout-groups/{id}/cycle/reset` volta ao Ciclo 1 e retira as execuções anteriores da contagem de ciclos (ciclo `0`), sem excluí-las. Nenhuma das ações é permitida com execução em andamento.
- `DELETE /api/workout-executions/{id}` e `DELETE /api/cardio/history/{id}` excluem definitivamente registros concluídos do próprio usuário.
- O calendário retorna horários em `DateTimeOffset` UTC e filtra os limites do mês em UTC. A conversão para a data local do navegador e a definição de fuso por usuário permanecem pendentes.
- A sequência retorna o ponto concluído mais recente e os próximos treinos, limitada a cinco itens. Treinos inativos não entram no quadro.
- Nome, descrição, ordem e contagem de exercícios refletem o cadastro vigente; associações removidas logicamente não entram na contagem. Editar o treino não reinicia sua conclusão no ciclo. Inativar remove o card, mas mantém execuções ativas acessíveis pelo ID e preserva o calendário; reativar restaura o estado do ciclo.