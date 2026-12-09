# Funcionalidade: Cadastro de Grupos Musculares

**Status:** Frontend integrado ao backend; imagens pendentes  
**Módulo:** Cadastros  
**Versão:** 1.1

## 1. Objetivo

Permitir o cadastro e a manutenção dos grupos musculares utilizados na classificação dos exercícios físicos disponíveis no Workout Tracker.

Os grupos musculares padrão são compartilhados entre os usuários. Cada usuário também pode criar grupos pessoais, visíveis apenas para sua conta. O backend controla a propriedade e a autorização.

Alongamento e Cardio também são disponibilizados como categorias padrão neste cadastro para classificar exercícios. Isso não implementa o registro específico de atividades cardiovasculares previsto para o futuro.

Exemplos:
- Peito
- Costas
- Bíceps
- Tríceps
- Ombros
- Pernas
- Abdômen
- Alongamento
- Cardio

## 2. Funcionalidades esperadas

- Consultar grupos musculares cadastrados.
- Cadastrar um novo grupo muscular.
- Editar um grupo muscular existente.
- Ativar ou inativar um grupo muscular.
- Associar uma imagem representativa a cada grupo muscular.

Não será permitida a exclusão definitiva de registros.

## 3. Estrutura dos dados

| Campo | Tipo lógico | Obrigatório | Descrição |
|---|---|---|---|
| Id | Inteiro | Sistema | Identificador único |
| IdUsuario | Identificador | Sistema | Usuário proprietário; nulo para grupos padrão |
| Nome | Texto (100) | Sim | Nome do grupo muscular |
| Descrição | Texto (500) | Não | Descrição do grupo muscular |
| Status | Booleano | Sim | Indica se o grupo está ativo |
| Foto | Imagem | Não | Imagem representativa do grupo muscular |

### 3.1. Observações técnicas

- Id: identificador gerado automaticamente pelo banco de dados.
- Nome: máximo de 100 caracteres.
- Descrição: máximo de 500 caracteres.
- Status: representa os estados Ativo e Inativo.
- Foto: imagem enviada pelo usuário, armazenada por meio de uma referência ao arquivo.

A estratégia definitiva de armazenamento das imagens será definida na implementação do backend.

## 4. Regras de negócio

### 4.1. Cadastro

- O nome do grupo muscular é obrigatório.
- O nome deve respeitar o limite de 100 caracteres.
- Será permitido cadastrar grupos musculares com nomes duplicados.
- A descrição é opcional.
- A imagem é opcional.
- Novos grupos musculares serão cadastrados como ativos.

### 4.2. Edição

- Deve ser possível alterar o nome.
- Deve ser possível alterar a descrição.
- Deve ser possível substituir a imagem.
- Deve ser possível remover a imagem cadastrada.
- Deve ser possível alterar o status.
- Grupos padrão não podem ser editados, ativados ou inativados pelo usuário.

### 4.3. Ativação e inativação

- Grupos inativos deverão permanecer armazenados.
- Grupos inativos não deverão aparecer nas opções de seleção durante o cadastro de novos exercícios.
- Grupos inativos deverão continuar disponíveis para consulta de registros históricos.
- Não será permitida a exclusão definitiva de grupos musculares.

### 4.4. Imagens

- O usuário poderá selecionar arquivos de imagem do computador ou dispositivo móvel.
- A imagem selecionada deverá ser apresentada em uma pré-visualização.
- Deve ser possível substituir uma imagem existente.
- Deve ser possível remover a imagem.
- Caso não exista imagem cadastrada, deverá ser apresentada uma imagem padrão.

São aceitas imagens JPEG, JPG e PNG de até 10 MB. Durante a etapa com mocks, a imagem padrão deverá ser um SVG cinza com ícone de anilha ou halteres de academia. No backend futuro, a imagem padrão será devolvida pelo backend.

## 5. Interface

### 5.1. Tela de consulta

A listagem deverá utilizar cards.

Cada card deverá apresentar:

- Imagem representativa.
- Nome do grupo muscular.
- Indicador de status para grupos pessoais e para eventuais padrões inativos.
- Ação para editar o cadastro.
- Identificação de grupo padrão, sem ação de edição.

A tela deverá possuir uma ação para cadastrar um novo grupo muscular.

Não haverá ação de exclusão.

### 5.2. Tela de cadastro e edição

Campos:

| Campo | Componente esperado |
|---|---|
| Nome | Campo de texto |
| Descrição | Campo de texto multilinha |
| Foto | Seletor de arquivo com pré-visualização |
| Status | Controle de ativação/inativação |

O campo Id não deverá ser exibido como campo editável.

### 5.3. Organização visual dos cards

- Os cards deverão possuir dimensões padronizadas.
- As imagens deverão ser exibidas inteiras, sem cortes, com borda e espaçamento interno.
- O nome deverá possuir destaque visual.
- O status deverá ser apresentado por meio de indicador visual, exceto o status ativo dos grupos padrão; a etiqueta padrão usa cor distinta.
- A ação de edição deverá ser facilmente identificável.
- Os cards deverão se adaptar à largura disponível da tela.

### 5.4. Comportamento responsivo

- Desktop: cards organizados em múltiplas colunas.
- Tablet: quantidade de colunas ajustada ao espaço disponível.
- Mobile: cards adaptados à largura da tela.

Não deverá ocorrer rolagem horizontal desnecessária.

## 6. Validações

- Nome obrigatório.
- Nome limitado a 100 caracteres.
- Não validar unicidade do nome.
- Descrição limitada a 500 caracteres.
- Validar formato e tamanho da imagem conforme parâmetros definidos.

## 7. Comportamentos da interface

A interface deverá contemplar:

- Carregamento dos grupos musculares.
- Listagem sem registros.
- Erro ao carregar os dados.
- Cadastro realizado com sucesso.
- Edição realizada com sucesso.
- Erros de validação.
- Pré-visualização da imagem selecionada.
- Confirmação visual ao inativar ou reativar um grupo muscular.

## 8. Dados simulados (Mock Data)

Inicialmente, a funcionalidade deverá utilizar dados simulados no frontend.

Exemplos:

| Id | Nome | Descrição | Status |
|---|---|---|---|
| 1 | Peito | Grupo muscular peitoral | Ativo |
| 2 | Costas | Grupo muscular dorsal | Ativo |
| 3 | Bíceps | Região anterior do braço | Ativo |
| 4 | Tríceps | Região posterior do braço | Ativo |
| 5 | Ombros | Região dos ombros | Ativo |
| 6 | Pernas | Membros inferiores | Ativo |
| 7 | Abdômen | Região abdominal | Ativo |

Os dados são exclusivamente ilustrativos.

## 9. Critérios de aceite

- [x] Deve ser possível visualizar os grupos musculares em cards.
- [x] Cada card deve apresentar imagem e nome, além do status quando aplicável.
- [x] Deve ser possível cadastrar um grupo muscular.
- [x] Deve ser possível editar um grupo muscular.
- [x] Deve ser possível alterar seu status.
- [ ] Deve ser possível selecionar uma imagem do dispositivo.
- [ ] Deve ser possível visualizar a imagem selecionada antes de salvar.
- [ ] Deve ser possível substituir ou remover uma imagem.
- [x] Deve ser permitido cadastrar nomes duplicados.
- [x] Grupos inativos não devem aparecer na seleção de novos exercícios.
- Não deve existir funcionalidade de exclusão definitiva.
- [x] A interface deve funcionar em desktop, tablet e dispositivos móveis.

## 10. Referências visuais

Não há referências visuais específicas para grupos musculares na documentação atual.

## 11. Pendências técnicas

- Definir a estratégia de armazenamento das imagens na implementação do backend.
- Implementar envio, substituição, remoção e entrega da imagem padrão no backend após definir essa estratégia.

## 12. Implementação no frontend

- A tela protegida lista grupos padrão e pessoais. Os pessoais podem ser cadastrados e editados; o status é alterado pelo formulário de edição e não há exclusão definitiva.
- O formulário de edição aparece abaixo do card selecionado sem alterar a ordem da lista, seguindo a convenção geral de interface.
- O serviço consulta e altera dados pela API autenticada, incluindo inativos na listagem administrativa. A autorização é realizada no backend.
- A seleção, substituição e remoção de fotos estão temporariamente indisponíveis até a implementação do armazenamento.
- Os grupos padrão com imagens fornecidas usam arquivos em `src/assets/img/grupo_muscular`; cards sem foto usam `public/assets/default-muscle-group.svg`. O Cadastro de Exercícios apresenta grupos padrão e pessoais ativos para novas associações.

## 13. Implementação no backend

- Os endpoints autenticados listam grupos padrão e próprios, com nomes duplicados permitidos e sem exclusão física. `IsDefault` identifica registros compartilhados; alteração e status são restritos aos próprios. A listagem padrão retorna apenas ativos; `includeInactive=true` inclui inativos para administração.
- As migrations adicionam os grupos padrão Peito, Costas, Pernas, Ombros, Bíceps, Tríceps, Abdômen, Alongamento e Cardio sem alterar os grupos pessoais existentes.
- As referências de imagens estáticas dos grupos padrão são fornecidas pela API. Ainda não há upload ou armazenamento de imagens pessoais; uma referência não nula enviada no contrato de cadastro ou edição é rejeitada.
- A proposta de interface de armazenamento e os contratos HTTP estão no README do backend.