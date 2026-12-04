# Grupos de Treino

**Versão:** 1.2  
**Status:** Frontend integrado ao backend; acesso aos treinos pendente

## 1. Objetivo

Permitir que o usuário crie e organize diferentes grupos de treino, utilizados para estruturar suas rotinas de musculação.

Um grupo de treino representa um conjunto de treinos organizados de acordo com um objetivo, uma estratégia ou uma divisão de treinamento.

Cada grupo poderá possuir vários treinos, como Treino A, Treino B e Treino C.

O usuário poderá cadastrar diferentes grupos de treino e selecionar qual deseja utilizar atualmente.

## 2. Conceito e organização

Um Grupo de Treino representa o nível superior de organização dos treinos do usuário.

Exemplo:

**Grupo de Treino: Foco em Peito**

- Treino A
- Treino B
- Treino C

**Grupo de Treino: Hipertrofia**

- Treino A
- Treino B
- Treino C
- Treino D

Cada grupo deverá possuir seus próprios treinos, permitindo que o usuário mantenha diferentes organizações de treinamento.

Grupos de treino não são compartilhados entre usuários. No backend, a autorização impede consultas e alterações por outras contas.

## 3. Funcionalidades e telas

### 3.1. Tela de Grupos de Treino

Deverá permitir visualizar, cadastrar e editar os grupos de treino do usuário.

A interface deverá apresentar os grupos cadastrados utilizando cards.

Cada card deverá apresentar:

- Nome do grupo de treino.
- Descrição, quando informada.
- Status (Ativo/Inativo).
- Indicação visual de grupo selecionado como atual.
- Quantidade de treinos cadastrados.
- Ação para editar o grupo.
- Ação para acessar os treinos do grupo, disponível quando a funcionalidade Treinos for implementada.
- Ação para selecionar o grupo como atual.

Deverá existir uma opção para cadastrar um novo grupo de treino.

A apresentação deverá ser responsiva, adaptando os cards para computadores, tablets e dispositivos móveis.

### 3.2. Cadastro e edição de Grupo de Treino

O formulário deverá possuir os seguintes campos:

| Campo | Tipo | Obrigatório | Descrição |
|---|---|---|---|
| Id | Inteiro | Sim | Identificador gerado pelo sistema |
| IdUsuario | Inteiro | Sim | Identificador do usuário proprietário do grupo |
| Nome | Texto (100) | Sim | Nome do grupo de treino |
| Descrição | Texto (500) | Não | Descrição ou objetivo do grupo |
| Status | Booleano | Sim | Indica se o grupo está ativo ou inativo |

**Observações:**

- O identificador `Id` deverá ser gerado automaticamente pelo sistema.
- O `IdUsuario` deverá ser preenchido automaticamente com o usuário autenticado.
- O `IdUsuario` não deverá ser apresentado como campo editável na interface.
- O usuário não poderá escolher ou alterar o proprietário do grupo pelo formulário.
- Novos grupos deverão ser criados com status ativo.

## 4. Seleção do Grupo de Treino atual

O sistema deverá permitir que o usuário selecione um dos grupos cadastrados para utilizar como seu grupo de treino atual.

Essa seleção deverá considerar o usuário, permitindo que cada usuário tenha sua própria escolha.

Regras previstas:

- O usuário poderá possuir vários grupos de treino cadastrados.
- Cada usuário poderá manter apenas um grupo de treino selecionado como atual por vez.
- A seleção deverá ser independente do cadastro e da edição dos grupos.
- Ao selecionar outro grupo, ele passará a ser o grupo atual do usuário.
- Somente grupos ativos poderão ser selecionados.
- A seleção atual deverá permanecer registrada para que o sistema consiga recuperá-la posteriormente.
- Um usuário não poderá selecionar como atual um grupo pertencente a outro usuário.

A seleção do grupo atual não deverá excluir ou alterar os demais grupos cadastrados.

## 5. Regras e comportamentos

- Um usuário poderá cadastrar vários grupos de treino.
- Cada grupo de treino deverá pertencer obrigatoriamente a um único usuário.
- O relacionamento entre usuário e grupo de treino será de um para muitos (1:N).
- Cada grupo de treino poderá possuir vários treinos.
- O usuário somente poderá visualizar e gerenciar seus próprios grupos de treino.
- O sistema deverá garantir que as operações respeitem o proprietário do grupo.
- O nome do grupo não precisará ser único.
- Não deverá existir validação que impeça nomes repetidos.
- O nome será obrigatório e deverá possuir no máximo 100 caracteres.
- A descrição será opcional e deverá possuir no máximo 500 caracteres.
- Novos grupos deverão ser criados como ativos.
- Grupos inativos não poderão ser selecionados como grupo atual.
- A inativação não deverá excluir os treinos associados.
- Não deverá existir exclusão física de grupos de treino.
- O grupo atual deverá ser identificado visualmente na listagem.
- O `IdUsuario` deverá ser controlado pelo sistema e não poderá ser alterado diretamente pelo usuário.

## 6. Critérios de aceite

- [x] Visualizar os grupos de treino cadastrados pelo usuário.
- [x] Criar um novo grupo de treino.
- [x] Editar um grupo de treino existente.
- [x] Preencher automaticamente o proprietário do grupo.
- [x] Não permitir alteração do proprietário pela interface.
- [x] Informar nome e descrição.
- [x] Ativar e inativar grupos de treino.
- [ ] Visualizar a quantidade de treinos de cada grupo.
- [ ] Acessar os treinos de um grupo.
- [x] Selecionar um grupo como atual.
- [x] Identificar visualmente qual grupo está selecionado.
- [x] Impedir a seleção de grupos inativos.
- [x] Impedir acesso ou alteração de grupos pertencentes a outros usuários.
- [x] Permitir nomes de grupos repetidos.
- [x] Manter os grupos e seus relacionamentos ao inativá-los.
- [x] Exibir corretamente a interface em computadores, tablets e celulares.

## 7. Dados simulados (Mock)

A primeira implementação do frontend deverá utilizar dados simulados para representar os grupos de treino.

Exemplo:

| Id | IdUsuario | Nome | Descrição | Quantidade de treinos | Status | Atual |
|---:|---:|---|---|---:|---|---|
| 1 | 10 | Foco em Peito | Rotina de hipertrofia | 3 | Ativo | Sim |
| 2 | 10 | Hipertrofia | Treinamento dividido | 4 | Ativo | Não |
| 3 | 10 | Treino Completo | Rotina geral | 2 | Ativo | Não |
| 4 | 10 | Condicionamento | Rotina anterior | 3 | Inativo | Não |

Os dados apresentados deverão ser utilizados apenas para demonstrar o funcionamento da interface durante o desenvolvimento inicial do frontend.

O `IdUsuario` será representado nos dados simulados para demonstrar o relacionamento entre usuário e grupo de treino.

## 8. Pontos pendentes de definição

Decisões registradas para os pontos que estavam pendentes:

- Um grupo de treino que já possui treinos poderá ser inativado normalmente?
Resposta: Sim
- Caso o grupo atualmente selecionado seja inativado, o sistema deverá solicitar a seleção de outro grupo ou simplesmente deixar o usuário sem grupo atual?
Resposta: Sem grupo atual
- Ao cadastrar o primeiro grupo de treino, ele deverá ser selecionado automaticamente como grupo atual?
Resposta: Sim
- O usuário poderá duplicar um grupo de treino, incluindo seus treinos e respectivas configurações?
Resposta: Não agora, vamos deixar como melhoria

## 9. Implementação no frontend

- A tela permite consultar, cadastrar, editar, ativar, inativar e selecionar como atual os grupos do usuário autenticado.
- O cadastro e a seleção atual são persistidos pela API. Ao cadastrar o primeiro grupo, ele é selecionado automaticamente; inativar o grupo atual deixa o usuário sem grupo atual.
- Na edição, o formulário aparece logo abaixo do card selecionado, sem alterar a ordem dos grupos, seguindo a convenção geral de interface.
- A Home compartilha os grupos e a seleção atual persistidos na API.
- Cada card apresenta a contagem dos treinos reais, incluindo inativos, e o acesso à tela de manutenção e composição dos treinos do grupo. Falhas ao consultar a contagem são sinalizadas sem inventar valores.

## 10. Implementação no backend

- A API autenticada persiste grupos próprios e a seleção atual em PostgreSQL, sem exclusão física. O primeiro grupo é selecionado automaticamente e inativar o atual remove a seleção.
- A propriedade é obtida da autenticação; consultas e alterações de grupos de outros usuários retornam `404`. Apenas grupos ativos podem ser selecionados.
- A API de Grupos de Treino não duplica a contagem de treinos. O frontend calcula a contagem administrativa a partir da consulta autenticada de Treinos; a Home retorna a contagem de treinos ativos do grupo atual.
- Os contratos HTTP e o comando de aplicação das migrations estão descritos no README do backend.