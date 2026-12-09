# Identidade Visual — Workout Tracker

**Status:** Padrões da autenticação aprovados para referência nas próximas telas

Este documento registra a identidade visual implementada nas telas de autenticação. Novas telas devem reutilizar esses padrões quando fizer sentido, respeitando suas necessidades funcionais.

## Marca

- Nome: Workout Tracker.
- Símbolo: monograma **WT** em branco sobre um quadrado verde-petróleo, acompanhado do nome da aplicação.
- Na autenticação, o símbolo mede 72 × 72 px, com cantos de 4 px; em telas de até 360 px, mede 64 × 64 px.

## Paleta da autenticação

| Uso | Cor |
|---|---|
| Texto principal | `#1b2b29` |
| Texto secundário | `#61736e` |
| Ações e símbolo WT | `#056d5e` |
| Ação principal em hover | `#005348` |
| Bordas de campos | `#ccd7d2` |
| Erros | `#ac4133` |
| Fundo do painel | `#f9fbf9` |
| Campos e texto do botão principal | `#ffffff` |
| Detalhe superior do painel | `#e7ae63` |

O fundo da autenticação usa uma fotografia de academia com sobreposição escura. A imagem é externa e depende de conexão. A Home reutiliza o verde-petróleo e a tipografia da autenticação, com cabeçalho escuro e área de conteúdo clara.

## Tipografia

- **DM Sans** para textos, campos e ações.
- **Outfit** para o monograma, nome da marca e títulos.
- Fontes carregadas do Google Fonts, com fallback para fonte sem serifa.
- Na autenticação, o título principal usa 30 px em telas maiores e 27 px em telas de até 600 px; rótulos usam 13 px.

## Componentes

### Botões e links

- A ação principal ocupa a largura disponível, tem 52 px de altura, fundo verde-petróleo, texto branco e raio de 4 px.
- Links e ações textuais usam verde-petróleo; controles indisponíveis são visualmente atenuados.
- O foco de teclado recebe contorno de 2 px em verde-petróleo.
- O login Google utiliza o botão oficial quando configurado. Ele e a opção futura Apple ficam empilhados, centralizados e ajustados à largura disponível, com 40 px de altura.

### Formulários

- Campos com rótulo visível, fundo branco, borda cinza-esverdeada, raio de 4 px e altura de 51 px.
- Foco identificado pela borda e contorno verde-petróleo; erros por borda e mensagem em vermelho.
- Mensagens de erro e sucesso ficam junto ao formulário; o cadastro usa checkbox para aceite dos termos.

### Edição em listagens

- Em listagens organizadas por cards, a edição deve manter o registro na posição original e apresentar o formulário imediatamente abaixo do card selecionado.
- O formulário não deve mover o card para outra área da página nem ocultar o contexto da listagem.
- Quando os campos e validações forem compatíveis, cadastro e edição devem reutilizar o mesmo formulário. O formulário de novo registro pode permanecer no início da listagem.

### Ícones

- O botão oficial Google apresenta sua própria marca; a opção futura Apple usa imagem decorativa acompanhada por texto.
- A seta `↗` acompanha a ação principal. Ainda não há biblioteca ou conjunto geral de ícones definido.

## Composição e espaçamento

- Painel de autenticação centralizado, com largura máxima de 510 px, borda superior de 4 px, raio de 6 px e sombra `0 24px 70px rgba(0, 0, 0, .22)`.
- O espaçamento interno do painel é de 38 px no topo, 52 px nas laterais e 34 px na base em telas maiores.
- As telas de login e cadastro compartilham a folha de estilos da autenticação; o cadastro acrescenta estilos para checkbox e mensagem de sucesso.

## Responsividade

- O painel respeita a largura disponível e a página permite rolagem vertical quando necessária.
- Até 600 px, o painel usa 24 px de espaçamento lateral; até 360 px, usa 20 px e reduz o monograma.
- Os controles mantêm largura adaptável e mensagens de validação ocupam espaço próprio.

## Sugestões para avaliação

- Definir tokens compartilhados entre autenticação e demais telas, após revisar a paleta global existente.
- Avaliar disponibilizar fontes, fotografia e logotipos localmente para reduzir a dependência de serviços externos, respeitando suas licenças e diretrizes de marca.
- Definir um conjunto consistente de ícones quando outras telas precisarem deles.