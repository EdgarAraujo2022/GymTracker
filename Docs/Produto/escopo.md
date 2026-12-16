# Escopo Funcional — Workout Tracker

**Versão:** 1.0  
**Status:** Em definição

## 1. Objetivo

O Workout Tracker será uma aplicação web responsiva para organização e acompanhamento de atividades físicas, com foco principal em musculação e atividades cardiovasculares.

O sistema deverá permitir que o usuário organize seus exercícios, monte seus treinos, registre suas atividades e acompanhe sua evolução ao longo do tempo.

Inicialmente, o desenvolvimento será direcionado ao uso pessoal, mas a estrutura funcional deverá considerar a possibilidade de suportar múltiplos usuários futuramente.

## 2. Funcionalidades previstas

O sistema será organizado nas seguintes funcionalidades:

### 2.1. Grupos Musculares

Permitir o cadastro e a manutenção dos grupos musculares utilizados para classificar os exercícios.

Exemplos:
- Peito
- Costas
- Bíceps
- Tríceps
- Ombros
- Pernas
- Abdômen

### 2.2. Exercícios

Permitir o cadastro e a manutenção de um catálogo de exercícios.

Cada exercício deverá estar associado a um grupo muscular principal e poderá possuir informações como nome, descrição e imagem ilustrativa.

O catálogo será utilizado como base para a montagem dos treinos.

### 2.3. Treinos

Permitir a criação e organização de treinos utilizando os exercícios cadastrados.

O usuário deverá conseguir montar diferentes treinos, organizar os exercícios e definir a estrutura de cada treino.

### 2.4. Execução do Treino

Permitir registrar a execução dos treinos realizados.

Deverá possibilitar o registro de informações como:
- Exercício realizado.
- Séries.
- Repetições.
- Carga utilizada.
- Data da execução.

O objetivo é registrar o que realmente foi realizado, permitindo consultar essas informações posteriormente.

### 2.5. Cardio

Permitir registrar atividades cardiovasculares realizadas pelo usuário.

Exemplos:
- Caminhada.
- Corrida.
- Bicicleta.
- Esteira.
- Elíptico.

As informações registradas poderão incluir duração, distância, data e outras métricas pertinentes à atividade.

### 2.6. Histórico

Disponibilizar uma consulta das atividades realizadas anteriormente.

Deverá permitir visualizar os registros de musculação e cardio, facilitando a recuperação das informações de cada atividade.

### 2.7. Evolução

Apresentar informações sobre o progresso do usuário ao longo do tempo.

Poderá utilizar os dados registrados nos treinos e atividades para apresentar indicadores, comparações e gráficos de evolução.

### 2.8. Dashboard

Disponibilizar uma visão geral das atividades do usuário.

Deverá apresentar indicadores e informações relevantes, como frequência de treinos, atividades recentes e dados de evolução.

### 2.9. Peso e Medidas Corporais

Permitir registrar peso e medidas corporais por data, importar exames de bioimpedância em PDF, consultar o histórico e acompanhar a evolução em gráficos na Home.

Detalhamento: [Peso e Medidas Corporais](../Funcionalidades/medidasCorporais.md).

## 3. Relacionamento entre as funcionalidades

As funcionalidades deverão trabalhar de maneira integrada, compartilhando informações quando necessário.

Fluxo funcional previsto:

1. O usuário cadastra os grupos musculares.
2. O usuário cadastra os exercícios e associa cada exercício a um grupo muscular principal.
3. O usuário utiliza os exercícios cadastrados para montar seus treinos.
4. O usuário executa os treinos e registra séries, repetições e cargas.
5. O usuário registra também suas atividades cardiovasculares.
6. O sistema mantém o histórico das atividades realizadas.
7. Os registros alimentam as informações de evolução e os indicadores do Dashboard.

## 4. Diretrizes gerais

- A aplicação deverá ser responsiva, permitindo utilização em computadores, tablets e celulares.
- A interface deverá manter uma identidade visual consistente em todas as funcionalidades.
- As funcionalidades deverão compartilhar componentes e padrões de navegação sempre que fizer sentido.
- Os dados deverão ser organizados considerando a possibilidade de suporte a múltiplos usuários no futuro.
- O histórico das atividades deverá ser preservado, mesmo quando cadastros relacionados forem inativados.
- O desenvolvimento deverá ocorrer de maneira incremental, com validação de cada funcionalidade.

## 5. Estratégia de desenvolvimento

O desenvolvimento será dividido em etapas:

**Etapa 1 — Definição do produto**
- Mapear as funcionalidades.
- Entender os relacionamentos entre elas.
- Definir os objetivos e limites do sistema.

**Etapa 2 — Especificação funcional**
- Detalhar campos, regras de negócio, validações e comportamentos.
- Definir os fluxos de utilização.
- Documentar os critérios de aceite.

**Etapa 3 — Identidade visual e layout**
- Definir cores, tipografia e componentes.
- Definir a estrutura de navegação.
- Criar referências visuais para as telas.

**Etapa 4 — Desenvolvimento do frontend**
- Criar a estrutura inicial da aplicação.
- Implementar o layout principal.
- Desenvolver as funcionalidades incrementalmente utilizando dados simulados.

**Etapa 5 — Backend e persistência**
- Desenvolver a API com ASP.NET Core.
- Implementar a persistência em PostgreSQL.
- Integrar o frontend com a API.

## 6. Observações

Este documento representa o escopo funcional inicial do Workout Tracker.

As funcionalidades descritas ainda poderão ser detalhadas, ajustadas ou ampliadas durante a etapa de levantamento de requisitos.

Nenhuma funcionalidade deverá ser considerada tecnicamente especificada apenas por estar listada neste documento.

As regras detalhadas e os comportamentos de cada funcionalidade deverão ser documentados individualmente em seus respectivos arquivos.

Novas funcionalidades poderão ser adicionadas conforme a evolução do projeto.