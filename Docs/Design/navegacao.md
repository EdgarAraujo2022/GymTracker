# Navegação

**Arquivo:** `docs/design/navegacao.md`  
**Versão:** 1.0  
**Status:** Em especificação

## 1. Objetivo

Definir a estrutura de navegação do Workout Tracker, as telas disponíveis e o fluxo que o usuário percorre desde o login até a execução de um treino.

Este documento descreve a navegação entre as funcionalidades. As regras e os comportamentos detalhados de cada tela ficam nos respectivos documentos funcionais.

## 2. Fluxo principal

```text
Login
  |
  v
Home / HomeTreino
  |
  +--> Iniciar ou registrar cardio
  |       |
  |       +--> Cronometrar, pausar, retomar, finalizar ou descartar
  |       +--> Informar duração manualmente
  |
  +--> Registrar peso e medidas
  |       |
  |       +--> Consultar e corrigir o histórico
  |
  +--> Selecionar Grupo de Treino
  |
  +--> Selecionar Treino
          |
          v
      Detalhes do Treino
          |
          +--> Visualizar exercícios
          |
          +--> Ver histórico do exercício (sem iniciar)
          |
          +--> Começar Treino
                  |
                  v
             Execução do Treino
                  |
                  +--> Selecionar exercício
                  |
                  +--> Registrar séries
                  |
                  +--> Registrar cargas e repetições
                  |
                  +--> Controlar descanso
                  |
                  +--> Finalizar treino
```

## 3. Estrutura do menu lateral

A aplicação terá um menu lateral reutilizável integrado ao layout principal. O botão de três barras abre o menu pela esquerda; ele pode ser fechado pelo botão de fechar, ao clicar fora ou pela tecla Escape. A opção atual é destacada, e o menu se adapta a desktop, tablet e celular.

### Home
- Home Treino: tela inicial, com grupo de treino atual, sequência de treinos, calendário de atividades e evolução de peso e medidas.
- Peso e Medidas: registro e histórico corporal, em `/medidas`.

### Cadastros
- Grupos de Treino
- Grupos Musculares
- Exercícios

### Outras funcionalidades
- Sair: encerra a sessão e retorna ao login.

Na implementação atual, Home, Peso e Medidas, Cadastros de Grupo de Treino, Grupos Musculares e Exercícios, detalhes/execução de treinos e Sair estão disponíveis. Configurações permanece prevista para uma etapa futura.

Os cadastros, Home, detalhes, execução e histórico de séries usam APIs autenticadas. A seleção de grupo na Home altera o grupo atual real. Cada card de Grupo de Treino mostra a contagem cadastrada e permite acessar `/grupos-treino/:groupId/treinos` para cadastrar, editar, ativar/inativar e montar os treinos desse grupo.

Ainda não há referências visuais específicas para Configurações; os detalhes da conta estão em [Autenticação e Gerenciamento de Usuários](../Funcionalidades/autenticacao.md).

O histórico por exercício está disponível nos detalhes, antes de iniciar, e durante a execução. A existência e o escopo de uma tela geral de histórico ainda precisam ser definidos. Cardio é acessado pela Home. A evolução corporal fica na Home e em Peso e Medidas; a evolução de desempenho nos treinos poderá ser incorporada posteriormente.

## 4. Descrição da navegação

### 4.1 Login

- Primeira tela apresentada ao usuário.
- Ao detectar sessão expirada em uma requisição autenticada, a aplicação retorna ao login e informa que é necessário entrar novamente.
- Após autenticação bem-sucedida, direciona para a Home Treino.
- O link Criar conta leva à tela de cadastro, que permite retornar ao login.
- O botão Google inicia o acesso social; uma conta nova exige aceite dos termos antes de entrar. Uma conta existente com o mesmo e-mail não é vinculada automaticamente.

Detalhamento: [Autenticação](../Funcionalidades/autenticacao.md).

### 4.2 Home Treino

- Apresenta o grupo de treino selecionado como atual.
- Permite trocar o grupo de treino.
- Os ícones da área do grupo atual permitem administrar seus treinos e abrir o painel de troca. O seletor fica recolhido até essa ação; a troca exige **Aplicar**, e **Cancelar** descarta a escolha.
- Exibe a sequência de treinos do grupo atual.
- Exibe o calendário mensal com os dias em que houve atividade registrada.
- Abaixo dos treinos e do calendário, em toda a largura, exibe a evolução do peso, das medidas e da composição corporal, com comparação de exames. **Registrar** e **Ver histórico** abrem `/medidas`.
- Permite iniciar, registrar ou retomar cardio pela ação no cabeçalho; o calendário abre os detalhes de cardio ou treino conforme o tipo.
- Sem execução ativa, o card abre os detalhes do treino; com execução em andamento, permite retomá-la diretamente pelo ID.
- Um treino concluído apresenta **Refazer treino** no card. A ação abre os detalhes com **Refazer Treino**, iniciando uma nova execução sem apagar a anterior ou seu histórico.
- Ao selecionar um dia do calendário, a lixeira de cada atividade permite excluir o registro, mediante confirmação.
- **Iniciar próximo ciclo** avança a contagem após a conclusão de todos os treinos; **Resetar ciclo** pede confirmação e volta ao Ciclo 1. Nenhuma das ações apaga execuções, séries ou atividades do calendário; a disponibilidade segue as regras da Home.

Detalhamento: [Home Treino](../Funcionalidades/homeTreino.md).

### 4.3 Detalhes do Treino

- Apresenta o nome do grupo e do treino selecionado.
- Exibe os exercícios configurados, respeitando a ordem definida; eles ficam bloqueados para abertura até o treino ser iniciado. Com execução ativa, cada exercício pode ser selecionado para abrir sua execução.
- A ação separada **Ver histórico** de cada exercício permite consultar registros anteriores no próprio card, mesmo antes de iniciar, sem criar uma execução. **Ocultar histórico** recolhe a consulta.
- Apresenta as informações planejadas de séries, repetições e descanso.
- Exibe o tempo estimado do planejamento; durante uma execução ativa, usa o planejamento original da execução.
- Apresenta o percentual das séries planejadas realizadas na execução ativa, calculado a partir de seu snapshot.
- Com execução ativa, mostra o horário de início no fuso local e o tempo decorrido, atualizado a cada segundo a partir do início persistido.
- Disponibiliza o botão **Começar Treino**, única ação que inicia uma nova execução, sem card ou diálogo de confirmação adicional.
- Ao iniciar, cria o registro da execução e direciona para a tela de execução.
- Se houver uma execução ativa do treino, permite retomá-la sem solicitar nova confirmação.
- **Continuar Treino** direciona ao próximo exercício com séries pendentes.

Detalhamento: [Treinos](../Funcionalidades/treinos.md) e [Execução do Treino](../Funcionalidades/execucaoDoTreino.md).

### 4.4 Execução do Treino

- Apresenta os exercícios do treino.
- Permite acessar os detalhes de cada exercício.
- Mostra o início e o tempo decorrido do treino em andamento, atualizado a cada segundo.
- Permite registrar, editar e excluir séries, com cargas, repetições e observações.
- Cada série salva é persistida imediatamente. Os resultados aparecem no histórico anterior e a atividade entra no calendário somente após finalizar a execução.
- Inicia automaticamente a barra regressiva do descanso configurado após o registro de cada série. Ela fica fixa no topo ao rolar a tela e emite sons no início, nos últimos 5 segundos e no fim.
- Ao completar as séries planejadas, marca o exercício com ✓ e avança ao próximo pendente.
- Permite finalizar o treino por meio do botão **Finalizar Treino**, retornando à Home, que mostra a [estimativa de calorias](../Funcionalidades/estimativaCalorias.md).
- A recarga consulta novamente a execução persistida pelo seu ID. Execuções concluídas podem ser abertas pelo calendário em modo somente leitura.

Detalhamento: [Execução do Treino](../Funcionalidades/execucaoDoTreino.md).

### 4.5 Cadastros

**Grupos Musculares**
- Consultar grupos padrão e pessoais; cadastrar, editar e inativar grupos pessoais.

Detalhamento: [Grupos Musculares](../Funcionalidades/cadastroGruposMusculares.md).

**Exercícios**
- Consultar exercícios padrão e pessoais; cadastrar, editar e inativar exercícios pessoais.
- Associar cada exercício a um grupo muscular.

Detalhamento: [Exercícios](../Funcionalidades/cadastroExercicios.md).

### 4.6 Grupos de Treino

- Consultar os grupos de treino cadastrados.
- Criar, editar e inativar grupos.
- Selecionar o grupo atual.
- Acessar os treinos associados ao grupo selecionado.
- Cadastrar e editar treinos e manter sua composição na tela do grupo, com formulários abaixo do card correspondente. O grupo original do treino não é alterado.

Detalhamento: [Grupos de Treino](../Funcionalidades/gruposTreino.md) e [Treinos](../Funcionalidades/treinos.md).

### 4.7 Peso e Medidas

- Registrar peso e medidas na data atual ou em uma data anterior.
- Importar o PDF de um exame de bioimpedância, conferir os dados e salvar.
- Consultar o histórico e corrigir registros, com o formulário abaixo do registro selecionado.
- Retornar à Home.

Detalhamento: [Peso e Medidas Corporais](../Funcionalidades/medidasCorporais.md).

## 5. Regras gerais de navegação

- O menu lateral deve permanecer disponível nas telas principais da aplicação.
- A navegação deve ser responsiva, adaptando-se a computadores, tablets e celulares.
- O usuário deve conseguir retornar à tela anterior sem perder informações já registradas.
- As telas de cadastro e execução devem manter o contexto necessário para o usuário.
- O acesso às funcionalidades deve respeitar a autenticação e os dados pertencentes ao usuário.
- A navegação não deve permitir acesso a treinos ou grupos pertencentes a outros usuários.

## 6. Fora do escopo desta especificação

Os seguintes detalhes serão definidos nos documentos funcionais ou de design correspondentes:

- Regras de validação dos formulários.
- Campos e comportamentos específicos de cada tela.
- Confirmações de ações e mensagens.
- Identidade visual, cores, tipografia e componentes.
- Histórico, evolução e cardio.

## 7. Critérios de aceite

- O usuário consegue entrar na aplicação e visualizar a Home Treino.
- O usuário consegue acessar os cadastros pelo menu lateral.
- O usuário consegue selecionar um grupo de treino.
- O usuário consegue selecionar um treino e visualizar seus exercícios.
- O usuário consegue iniciar a execução do treino.
- O usuário consegue acessar os exercícios durante a execução.
- O usuário consegue finalizar o treino.
- A navegação funciona em diferentes tamanhos de tela.