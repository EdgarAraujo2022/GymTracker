# Funcionalidade: Cadastro de Exercícios

**Status:** Frontend integrado ao backend; imagens pendentes  
**Módulo:** Cadastros  
**Versão:** 1.2

## 1. Objetivo

Permitir o cadastro e a manutenção dos exercícios físicos utilizados na montagem dos treinos no Workout Tracker.

Cada exercício pertence ao usuário proprietário do grupo muscular associado. Exercícios e grupos musculares não são compartilhados entre usuários; não é necessário repetir o identificador do usuário no exercício para identificar sua propriedade. A autorização definitiva será garantida no backend.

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

A estratégia definitiva de armazenamento das imagens será definida na implementação do backend.

### 3.2. Associação com grupo muscular

O relacionamento entre Grupo Muscular e Exercício será de um para muitos (1:N).

Regras:
- Um grupo muscular poderá estar associado a vários exercícios.
- O grupo muscular associado deverá pertencer ao usuário proprietário do exercício.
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

São aceitas imagens JPEG, JPG e PNG de até 10 MB. Durante a etapa com mocks, a imagem padrão deverá ser um SVG cinza com ícone de anilha ou halteres de academia. No backend futuro, a imagem padrão será devolvida pelo backend.

## 5. Interface

### 5.1. Tela de consulta

A listagem deverá utilizar cards.

Cada card deverá apresentar:

- Imagem representativa do exercício.
- Nome do exercício.
- Nome do grupo muscular associado.
- Indicador de status.
- Ação para editar o cadastro.

A tela deverá possuir uma ação para cadastrar um novo exercício.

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
- As imagens deverão manter proporções consistentes.
- O nome do exercício deverá possuir destaque visual.
- O grupo muscular deverá ser apresentado como informação complementar.
- O status deverá ser apresentado por meio de indicador visual.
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
- [x] Cada card deve apresentar imagem, nome, grupo muscular e status.
- [x] Deve ser possível cadastrar um exercício.
- [x] Deve ser possível editar um exercício.
- [x] Deve ser possível alterar seu status.
- [x] Deve ser possível associar um grupo muscular ativo ao exercício.
- [ ] Deve ser possível selecionar uma imagem do dispositivo.
- [ ] Deve ser possível visualizar a imagem selecionada antes de salvar.
- [ ] Deve ser possível substituir ou remover uma imagem.
- [x] Deve ser permitido cadastrar exercícios com nomes duplicados.
- [ ] Exercícios inativos não devem aparecer na seleção de novos treinos.
- [x] Não deve existir funcionalidade de exclusão definitiva.
- [x] A interface deve funcionar em desktop, tablet e dispositivos móveis.

## 10. Referências visuais

Não há referências visuais específicas para exercícios na documentação atual.

## 11. Pendências técnicas

- Definir a estratégia de armazenamento das imagens na implementação do backend.
- Implementar envio, substituição, remoção e entrega da imagem padrão no backend após definir essa estratégia.

## 12. Implementação no frontend

- A tela protegida permite consultar, cadastrar e editar exercícios; o status é controlado pelo formulário de edição e não há exclusão definitiva.
- Cada exercício pertence ao proprietário do grupo muscular associado. A API determina a propriedade e retorna o nome do grupo associado.
- O ComboBox apresenta grupos musculares ativos retornados pela API para o usuário autenticado. A tela valida a associação e o backend verifica a propriedade e o status.
- A edição pode alterar o grupo muscular e mantém o formulário abaixo do card selecionado, sem reordenar a lista.
- A seleção, substituição e remoção de fotos estão temporariamente indisponíveis. Cards usam `public/assets/default-exercise.svg`.
- A filtragem de exercícios inativos ao montar novos treinos permanece pendente até a implementação da funcionalidade Treinos. A listagem administrativa consulta a API incluindo inativos.

## 13. Implementação no backend

- Exercícios são associados a um grupo muscular próprio, sem duplicar o identificador do usuário. Grupos inexistentes ou de outros usuários não são acessíveis; o grupo precisa estar ativo no cadastro e na edição.
- A listagem padrão retorna exercícios ativos; `includeInactive=true` inclui inativos, e a consulta por ID permite consultá-los. A inativação do grupo muscular não altera nem exclui seus exercícios.
- A referência de imagem é reservada, mas permanece nula: ainda não há upload, armazenamento ou entrega da imagem padrão. Uma referência não nula no cadastro ou edição é rejeitada.
- Os contratos HTTP e a proposta de armazenamento de imagens estão no README do backend.