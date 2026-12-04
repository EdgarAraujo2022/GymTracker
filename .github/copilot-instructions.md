# Instruções do Workout Tracker

## Produto e escopo

- O Workout Tracker é uma aplicação web responsiva para organizar treinos de musculação, exercícios e atividades cardiovasculares, registrar execuções e acompanhar evolução.
- O uso inicial é pessoal, com estrutura preparada para múltiplos usuários. Não implementar gestão de academias ou alunos sem solicitação e especificação.
- Os requisitos estão em `Docs/Produto/`, `Docs/Funcionalidades/`, `Docs/Design/` e `Docs/Arquitetura/`. Consulte os Markdown pertinentes antes de desenvolver; caminhos diferenciam maiúsculas e minúsculas.
- Funcionalidades previstas ou propostas não devem ser tratadas como implementadas ou aprovadas apenas por aparecerem nos documentos.

## Tecnologias e arquitetura

- O frontend está em `FrontEnd/` e usa Angular, TypeScript, HTML e SCSS. Nesta fase, trabalhe com frontend e mocks, sem implementar backend ou banco de dados, salvo solicitação explícita.
- O backend utiliza ASP.NET Core/.NET 10, API REST, PostgreSQL e Entity Framework Core; não antecipe decisões de implementação ainda pendentes.
- Respeite a organização Angular existente por funcionalidades, `core`, `layout` e `data-access`. Mantenha componentes focados em apresentação e interação e acesso a dados em serviços e contratos apropriados.
- Mantenha dados fictícios fora dos componentes e consistentes entre funcionalidades. Preserve a possibilidade de substituir mocks por uma API sem reconstruir as telas.
- Reutilize componentes, serviços e estilos existentes quando fizer sentido. Evite duplicação, abstrações prematuras e bibliotecas sem necessidade justificada.
- Siga os padrões existentes de componentes standalone, Angular Router, formulários reativos e recursos nativos de estado. Consulte `Docs/Arquitetura/arquitetura.md` antes de mudanças arquiteturais.

## Regras de negócio e dados

- Consulte os documentos funcionais correspondentes antes de implementar. Não invente campos, validações, regras ou comportamentos; esclareça decisões necessárias que ainda não estejam definidas.
- Cada usuário possui seus próprios grupos musculares, exercícios, grupos de treino e treinos; esses dados não são compartilhados entre usuários.
- Respeite os relacionamentos documentados: exercícios pertencem a um grupo muscular; treinos pertencem a um grupo de treino. A propriedade pode ser obtida pelo relacionamento, sem duplicar identificadores desnecessariamente.
- Preserve o histórico e as regras de ativação, inativação e exclusão definidas para cada funcionalidade.

## Identidade visual

- Consulte `Docs/Design/identidade-visual.md` e `Docs/Design/navegacao.md` antes de criar ou alterar telas.
- Mantenha consistência com a identidade WT aprovada, reutilize padrões visuais e estilos quando apropriado e garanta responsividade em desktop, tablet e celular.
- Trate referências visuais como inspiração e respeite os comportamentos funcionais documentados.

## Autenticação e segurança

- Preserve a autenticação existente e utilize o contexto do usuário autenticado para apresentar e acessar seus dados.
- Nunca confie em identificadores de usuário fornecidos livremente pelo frontend como prova de propriedade. O backend futuro deverá autenticar, autorizar e garantir o isolamento de dados entre usuários.
- Mocks e guards no frontend não são mecanismos de segurança ou persistência definitiva. Não armazene senhas em texto puro nem utilize credenciais reais em dados simulados.

## Documentação e forma de trabalho

- Analise o código e a documentação relevantes antes de alterar; implemente somente o escopo solicitado e preserve funcionalidades existentes.
- Quando uma implementação alterar uma regra, comportamento ou decisão visual aprovada, atualize o Markdown correspondente, inclusive a navegação quando necessário. Não crie documentos duplicados nem registre sugestões como decisões aprovadas.
- Valide as alterações com testes e build adequados ao escopo. Em `FrontEnd/`, use `npm test -- --watch=false` e `npm run build` quando aplicável; informe verificações que não puder executar.
- Ao concluir, apresente um resumo dos arquivos criados e alterados e das limitações ou decisões pendentes relevantes.