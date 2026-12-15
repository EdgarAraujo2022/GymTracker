# Funcionalidade: Cadastro de Exercícios

**Status:** Frontend integrado ao backend  
**Módulo:** Cadastros  
**Versão:** 1.2

## 1. Objetivo

Permitir o cadastro e a manutenção dos exercícios físicos utilizados na montagem dos treinos no Workout Tracker.

Os exercícios padrão são compartilhados entre usuários. Cada usuário também pode criar exercícios pessoais, inclusive associados a grupos musculares padrão. A propriedade do exercício é independente da propriedade do grupo e é controlada pelo backend.

Exemplos:
- Supino Inclinado
- Remada
- Rosca Direta
- Tríceps Testa
- Elevação Lateral
- Agachamento
- Abdominal

## 2. Funcionalidades esperadas

- Consultar exercícios cadastrados.
- Cadastrar um novo exercício.
- Editar um exercício existente.
- Ativar ou inativar um exercício.
- Associar uma imagem representativa a cada exercício.
- Associar um grupo muscular ao exercício.

Não será permitida a exclusão definitiva de registros.

## 3. Estrutura dos dados

| Campo | Tipo lógico | Obrigatório | Descrição |
|---|---|---|---|
| Id | Inteiro | Sistema | Identificador único |
| IdUsuario | Identificador | Sistema | Proprietário do exercício; nulo para exercícios padrão |
| IdGrupoMuscular | Inteiro | Sim | Identificador do grupo muscular associado |
| Nome | Texto (100) | Sim | Nome do exercício |
| Descrição | Texto (500) | Não | Descrição do exercício |
| Status | Booleano | Sim | Indica se o exercício está ativo |
| Foto | Imagem | Não | Imagem representativa do exercício |

### 3.1. Observações técnicas

- Id: identificador gerado automaticamente pelo banco de dados.
- IdGrupoMuscular: referência ao cadastro de Grupos Musculares.
- Nome: máximo de 100 caracteres.
- Descrição: máximo de 500 caracteres.
- Status: representa os estados Ativo e Inativo.
- Foto: imagem enviada pelo usuário, armazenada por meio de uma referência ao arquivo.

As imagens pessoais são guardadas no backend em armazenamento privado; o campo `imageReference` contém a URL de acesso autenticado. Imagens padrão continuam estáticas no frontend.

### 3.2. Associação com grupo muscular

O relacionamento entre Grupo Muscular e Exercício será de um para muitos (1:N).

Regras:
- Um grupo muscular poderá estar associado a vários exercícios.
- Um exercício pessoal pode ser associado a um grupo muscular padrão ou a um grupo do próprio usuário. Um exercício padrão utiliza um grupo padrão.
- Cada exercício deverá possuir obrigatoriamente um único grupo muscular principal.
- Não será permitido associar mais de um grupo muscular ao mesmo exercício.
- Por exemplo, o exercício Supino pode estar associado apenas ao grupo muscular Peito.
- A interface deverá utilizar um ComboBox para seleção do grupo muscular.
- O ComboBox deverá apresentar somente grupos musculares ativos.
- O sistema deverá armazenar o identificador do grupo muscular selecionado (`IdGrupoMuscular`).

## 4. Regras de negócio

### 4.1. Cadastro

- O grupo muscular é obrigatório.
- O nome do exercício é obrigatório.
- O nome deve respeitar o limite de 100 caracteres.
- Será permitido cadastrar exercícios com nomes duplicados.
- A descrição é opcional.
- A imagem é opcional.
- Novos exercícios serão cadastrados como ativos.

### 4.2. Edição

- Deve ser possível alterar o grupo muscular associado.
- Deve ser possível alterar o nome.
- Deve ser possível alterar a descrição.
- Deve ser possível substituir a imagem.
- Deve ser possível remover a imagem cadastrada.
- Deve ser possível alterar o status.
- Exercícios padrão não podem ser editados, ativados ou inativados pelo usuário.

### 4.3. Ativação e inativação

- Exercícios inativos deverão permanecer armazenados.
- Exercícios inativos não deverão aparecer nas opções de seleção durante a montagem de novos treinos.
- Exercícios inativos deverão continuar disponíveis para consulta de registros históricos.
- Não será permitida a exclusão definitiva de exercícios.

### 4.4. Imagens

- O usuário poderá selecionar arquivos de imagem do computador ou dispositivo móvel.
- A imagem selecionada deverá ser apresentada em uma pré-visualização.
- Deve ser possível substituir uma imagem existente.
- Deve ser possível remover a imagem.
- Caso não exista imagem cadastrada, deverá ser apresentada uma imagem padrão.

São aceitas imagens JPEG, JPG e PNG de até 10 MB e 100 megapixels. O conteúdo é validado no backend. Na ausência de imagem, o frontend apresenta o SVG padrão.

## 5. Interface

### 5.1. Tela de consulta

A listagem deverá utilizar cards.

Cada card deverá apresentar:

- Imagem representativa do exercício.
- Nome do exercício.
- Nome do grupo muscular associado.
- Indicador de status para exercícios pessoais e para eventuais padrões inativos.
- Ação para editar o cadastro.
- Identificação de exercício padrão, sem ação de edição.

A tela deverá possuir uma ação para cadastrar um novo exercício.

Filtros combináveis permitem buscar pelo nome, pelo grupo muscular (inclusive inativo) e pela situação. O painel começa recolhido e é aberto por um botão de filtro; o botão indica a quantidade de filtros ativos. Ao recolher o painel, os filtros continuam aplicados. Os grupos são identificados como padrão ou pessoal para distinguir nomes repetidos. Inicialmente, todos os exercícios são exibidos. A listagem informa quando não há resultados e oferece a limpeza dos filtros. Durante a edição, os filtros ficam indisponíveis para preservar o formulário.

Não haverá ação de exclusão.

### 5.2. Tela de cadastro e edição

Campos:

| Campo | Componente esperado |
|---|---|
| Grupo muscular | ComboBox com grupos musculares ativos |
| Nome | Campo de texto |
| Descrição | Campo de texto multilinha |
| Foto | Seletor de arquivo com pré-visualização |
| Status | Controle de ativação/inativação |

O campo Id não deverá ser exibido como campo editável.

### 5.3. Organização visual dos cards

- Os cards deverão possuir dimensões padronizadas.
- As imagens deverão ser exibidas inteiras, sem cortes, em uma área proporcional com borda e espaçamento interno.
- O nome do exercício deverá possuir destaque visual.
- O grupo muscular deverá ser apresentado como informação complementar.
- O status deverá ser apresentado por meio de indicador visual, exceto o status ativo dos exercícios padrão.
- A identificação de exercício padrão aparece em cor distinta; se estiver inativo, o status também é exibido.
- A ação de edição deverá ser facilmente identificável.
- Os cards deverão se adaptar à largura disponível da tela.

### 5.4. Comportamento responsivo

- Desktop: cards organizados em múltiplas colunas.
- Tablet: quantidade de colunas ajustada ao espaço disponível.
- Mobile: cards adaptados à largura da tela.

Não deverá ocorrer rolagem horizontal desnecessária.

## 6. Validações

- Grupo muscular obrigatório.
- Não permitir associação com grupo muscular inativo em novos cadastros.
- Nome obrigatório.
- Nome limitado a 100 caracteres.
- Não validar unicidade do nome.
- Descrição limitada a 500 caracteres.
- Validar formato e tamanho da imagem conforme parâmetros definidos.

## 7. Comportamentos da interface

A interface deverá contemplar:

- Carregamento dos exercícios.
- Listagem sem registros.
- Erro ao carregar os dados.
- Cadastro realizado com sucesso.
- Edição realizada com sucesso.
- Erros de validação.
- Pré-visualização da imagem selecionada.
- Carregamento dos grupos musculares disponíveis.
- Mensagem quando não existirem grupos musculares ativos para associação.
- Confirmação visual ao inativar ou reativar um exercício.

## 8. Dados simulados (Mock Data)

Inicialmente, a funcionalidade deverá utilizar dados simulados no frontend.

Exemplos:

| Id | Grupo muscular | Nome | Descrição | Status |
|---|---|---|---|---|
| 1 | Peito | Supino Inclinado | Exercício com foco na região superior do peitoral | Ativo |
| 2 | Costas | Remada | Exercício com foco nos músculos das costas | Ativo |
| 3 | Bíceps | Rosca Direta | Exercício com foco no bíceps | Ativo |
| 4 | Tríceps | Tríceps Testa | Exercício com foco no tríceps | Ativo |
| 5 | Ombros | Elevação Lateral | Exercício com foco nos deltoides laterais | Ativo |
| 6 | Pernas | Agachamento | Exercício com foco nos membros inferiores | Ativo |
| 7 | Abdômen | Abdominal | Exercício com foco na região abdominal | Ativo |
| 8 | Peito | Supino reto | | Ativo |
| 9 | Peito | Crucifixo | | Ativo |
| 10 | Costas | Remada baixa | | Ativo |

Os dados são exclusivamente ilustrativos.

## 9. Critérios de aceite

- [x] Deve ser possível visualizar os exercícios em cards.
- [x] Cada card deve apresentar imagem, nome e grupo muscular, além do status quando aplicável.
- [x] Deve ser possível cadastrar um exercício.
- [x] Deve ser possível editar um exercício.
- [x] Deve ser possível alterar seu status.
- [x] Deve ser possível associar um grupo muscular ativo ao exercício.
- [x] Deve ser possível selecionar uma imagem do dispositivo.
- [x] Deve ser possível visualizar a imagem selecionada antes de salvar.
- [x] Deve ser possível substituir ou remover uma imagem.
- [x] Deve ser permitido cadastrar exercícios com nomes duplicados.
- [ ] Exercícios inativos não devem aparecer na seleção de novos treinos.
- [x] Não deve existir funcionalidade de exclusão definitiva.
- [x] A interface deve funcionar em desktop, tablet e dispositivos móveis.

## 10. Referências visuais

Não há referências visuais específicas para exercícios na documentação atual.

## 11. Pendências técnicas

- Em produção, configurar armazenamento persistente fora de diretórios públicos e backups, incluindo as versões usadas pelo histórico.

## 12. Implementação no frontend

- A tela protegida permite consultar, cadastrar e editar exercícios; o status é controlado pelo formulário de edição e não há exclusão definitiva.
- A API determina a propriedade do exercício e retorna o nome do grupo e a indicação de padrão.
- O ComboBox apresenta grupos musculares ativos padrão e próprios. A tela valida a associação e o backend verifica o acesso e o status.
- A edição pode alterar o grupo muscular e mantém o formulário abaixo do card selecionado, sem reordenar a lista.
- A seleção, pré-visualização, substituição e remoção de fotos pessoais estão disponíveis. As imagens privadas são carregadas por requisição autenticada, inclusive nos treinos e execuções; os padrões continuam em `src/assets/img/treino`. Sem imagem é usado `public/assets/default-exercise.svg`.
- Cadastro e foto são operações separadas; se o envio falhar após o cadastro, o exercício fica salvo e a edição permanece aberta para nova tentativa.
- A filtragem de exercícios inativos ao montar novos treinos permanece pendente até a implementação da funcionalidade Treinos. A listagem administrativa consulta a API incluindo inativos.

## 13. Implementação no backend

- Exercícios pessoais têm proprietário próprio, independentemente do grupo. Grupos inexistentes ou de outros usuários não são acessíveis; o grupo padrão ou próprio precisa estar ativo no cadastro e na edição. `IsDefault` identifica os exercícios compartilhados; alteração e status são restritos aos próprios.
- A listagem padrão retorna exercícios ativos; `includeInactive=true` inclui inativos, e a consulta por ID permite consultá-los. A inativação do grupo muscular não altera nem exclui seus exercícios.
- As migrations cadastram 48 exercícios padrão de musculação e quatro de cardio, incluindo variantes adicionais de máquinas e barra W. A migration `AddLowerBodyMachineExercises` acrescenta Afundo, Adutora, Mesa flexora, Stiff halteres, Hip thrust e Abdutora, sem alterar exercícios pessoais. Os exercícios sem imagem utilizam o SVG padrão. A promoção dos exercícios pessoais existentes é uma operação explícita no banco local, preservando IDs e vínculos; a migration não altera exercícios pessoais de outros usuários. Referências não são aceitas nos contratos de cadastro/edição; a API gera a referência ao receber a foto.
- Fotos pessoais são acessíveis apenas ao proprietário. Substituir ou remover a foto atual preserva versões anteriores para os snapshots de execução; a remoção não apaga imediatamente os arquivos históricos.
- Os contratos HTTP e a proposta de armazenamento de imagens estão no README do backend.