# Autenticação e Gerenciamento de Usuários

**Versão:** 1.1  
**Status:** Autenticação integrada à API; recursos adicionais de conta em especificação

## Referência

[Referências do Login](../Design/referencias/login/)

- Todos os arquivos
- Ja deixar preparado autenticação usando rede social, porem, nessa primeira entrega vamos deixar desabilidade
- Ideia de autenticação criar um padrao de cores e letras conforme as melhores praticas de UX

## 1. Objetivo

Disponibilizar mecanismos seguros de cadastro, autenticação e gerenciamento de usuários no Workout Tracker.

Cada usuário deverá possuir sua própria conta, permitindo que seus grupos de treino, exercícios, execuções, históricos e demais informações sejam associados exclusivamente a ele.

O sistema utilizará autenticação tradicional por e-mail e senha.

A estrutura deverá permitir a evolução futura para múltiplos usuários, mantendo o isolamento dos dados de cada conta.

## 2. Tela de Login

A tela inicial de acesso deverá apresentar:

- Logotipo e nome do Workout Tracker.
- Campo de e-mail.
- Campo de senha.
- Opção para visualizar ou ocultar a senha.
- Botão Entrar.
- Link Esqueci minha senha.
- Link Criar conta.

Na implementação atual, as opções visuais do Google e da Apple estão identificadas como futuras e não são interativas.

### 2.1. Login com e-mail e senha

O usuário deverá informar seu e-mail e senha cadastrados.

Após a autenticação bem-sucedida:

- O sistema deverá iniciar uma sessão autenticada.
- O usuário deverá ser direcionado para a tela inicial.
- Os dados apresentados deverão pertencer exclusivamente ao usuário autenticado.

Em caso de falha, apresentar uma mensagem genérica de credenciais inválidas.

Contas com endereço de e-mail pendente de confirmação não poderão acessar as funcionalidades protegidas do sistema.

## 3. Cadastro de Usuário

O usuário deverá conseguir criar uma conta utilizando e-mail e senha.

### 3.1. Campos

| Campo | Tipo | Obrigatório |
|---|---|---|
| Nome | Texto | Sim |
| E-mail | E-mail | Sim |
| Senha | Senha | Sim |
| Confirmar senha | Senha | Sim |
| Aceite dos termos e política de privacidade | Checkbox | Sim |

### 3.2. Regras do cadastro

- O e-mail deverá possuir formato válido.
- Não deverá ser permitido cadastrar duas contas com o mesmo endereço de e-mail.
- A senha deverá atender aos requisitos de segurança definidos pelo sistema.
- A confirmação da senha deverá ser igual à senha informada.
- O usuário deverá aceitar os termos e a política de privacidade.
- A senha nunca deverá ser armazenada em texto puro.
- Após o cadastro, deverá ser enviado um e-mail para confirmação do endereço.
- A conta deverá possuir situação de e-mail pendente até a confirmação.

### 3.3. Confirmação de e-mail

O usuário receberá um link de confirmação por e-mail.

Ao acessar o link:

- O sistema deverá validar o token.
- Confirmar o endereço de e-mail.
- Liberar o acesso às funcionalidades protegidas.

O link deverá possuir prazo de validade e ser de utilização única.

Enquanto o endereço não estiver confirmado, o usuário não poderá utilizar as funcionalidades protegidas do sistema.

### 3.4. Confirmação no ambiente de desenvolvimento

O cadastro e a conta são reais, persistidos no backend. Em Development, somente a entrega do e-mail é simulada: as mensagens ficam em uma caixa de saída em memória, sem envio para uma caixa postal externa.

Para confirmar uma conta no ambiente local:

1. Abrir [a caixa de saída de desenvolvimento](http://localhost:4200/api/dev/emails), acessível pelo proxy Angular. A consulta direta da API é `GET /api/dev/emails`.
2. Localizar a mensagem pelo campo `recipient`, correspondente ao e-mail cadastrado.
3. Abrir no navegador a URL de confirmação presente no campo `body`.
4. Após a confirmação, retornar ao login e informar as credenciais cadastradas.

As mensagens são perdidas quando a API reinicia, mas isso não apaga a conta. Se a mensagem não estiver mais disponível ou o link tiver expirado, acessar [a tela de confirmação local](http://localhost:4200/confirmar-email), solicitar o reenvio e consultar novamente a caixa de saída.

Esse recurso existe somente em Development e contém links com tokens de confirmação ou recuperação; não deve ser exposto em homologação ou produção. O provedor de envio real ainda precisa ser escolhido e configurado.

## 4. Recuperação de Senha

A tela deverá disponibilizar a opção de recuperação de senha.

### 4.1. Fluxo

1. O usuário informa seu endereço de e-mail.
2. O sistema envia um link de recuperação.
3. O usuário acessa o link.
4. O sistema apresenta os campos para cadastrar uma nova senha.
5. O usuário confirma a nova senha.
6. A senha é atualizada.

### 4.2. Regras

- O link deverá possuir validade limitada.
- O token deverá ser de utilização única.
- O sistema não deverá revelar se o endereço informado possui ou não cadastro.
- Após a alteração, o usuário poderá realizar login com a nova senha.
- Tokens de recuperação utilizados ou expirados não poderão ser reutilizados.

## 5. Gerenciamento da Conta

Após entrar no sistema, o usuário deverá conseguir acessar as informações básicas da própria conta.

### 5.1. Informações do usuário

| Campo | Tipo | Descrição |
|---|---|---|
| Id | int ou identificador equivalente | Identificador do usuário |
| Nome | Texto | Nome do usuário |
| E-mail | E-mail | Endereço de acesso |
| EmailConfirmado | bool | Situação da confirmação |
| Status | bool | Situação da conta |
| DataCadastro | datetime | Data de criação |

### 5.2. Funcionalidades

- Visualizar os dados da conta.
- Alterar o nome.
- Alterar o e-mail, mediante validação do novo endereço.
- Alterar a senha.
- Encerrar a sessão.

### 5.3. Alteração de e-mail

A alteração do endereço de e-mail deverá seguir um fluxo de confirmação.

1. O usuário informa o novo endereço.
2. O sistema envia um link de confirmação para o novo endereço.
3. O endereço atual continua sendo utilizado até a confirmação.
4. Após a confirmação, o novo endereço passa a ser utilizado como endereço principal da conta.

O novo endereço não poderá estar associado a outra conta.

## 6. Sessão e Autenticação

Após o login, o sistema deverá manter o usuário autenticado enquanto sua sessão estiver válida.

### 6.1. Duração da sessão

A sessão deverá possuir validade de 120 minutos, utilizando o mecanismo de expiração deslizante (Sliding Expiration).

Regras:

- A validade inicial será de 120 minutos após a autenticação.
- Cada requisição autenticada válida ao backend deverá renovar o prazo da sessão.
- A renovação deverá ocorrer no backend.
- A cada renovação, o prazo de validade deverá ser atualizado para mais 120 minutos.
- O sistema não deverá encerrar a sessão enquanto estiver recebendo requisições autenticadas válidas dentro do prazo permitido.
- Caso não ocorram requisições válidas durante 120 minutos, a sessão deverá expirar.
- Requisições de autenticação, login e recuperação de senha não deverão ser consideradas atividades de uma sessão autenticada.

### 6.2. Comportamento da interface

- Proteger as rotas e funcionalidades que exigem autenticação.
- Redirecionar usuários não autenticados para a tela de login.
- Permitir encerrar a sessão por meio do logout.
- Identificar quando a sessão expirar.
- Informar o usuário quando for necessário realizar uma nova autenticação.
- Impedir acesso às funcionalidades protegidas quando a sessão estiver expirada.

### 6.3. Permanecer conectado

Disponibilizar a opção de permanecer conectado.

O comportamento e a duração dessa opção deverão ser definidos considerando o mecanismo de autenticação utilizado no backend.

### 6.4. Execução de treino

A sessão deverá considerar o contexto de utilização durante a execução de um treino.

O comportamento de expiração por inatividade durante uma execução deverá seguir a decisão registrada nos pontos pendentes deste documento.

A execução de um treino não deverá perder seus registros caso seja necessário realizar uma nova autenticação.

## 7. Isolamento dos Dados

Cada usuário deverá possuir seus próprios dados.

Exemplos:

- Grupos de treino.
- Treinos.
- Exercícios personalizados, quando aplicável.
- Execuções de treino.
- Registros de séries.
- Histórico.
- Cardio.

Um usuário não poderá consultar, alterar ou excluir informações pertencentes a outra conta.

O controle de acesso deverá ser aplicado no backend, não apenas escondendo informações na interface.

A identificação do usuário deverá ser obtida a partir da sessão autenticada, nunca confiando em um identificador de usuário enviado livremente pelo frontend.

## 8. Segurança

O sistema deverá seguir as seguintes diretrizes:

- Utilizar ASP.NET Core Identity para gerenciamento de usuários e senhas.
- Armazenar senhas utilizando mecanismos seguros de hash e derivação de chave.
- Não armazenar senhas em texto puro.
- Aplicar limitação de tentativas de autenticação.
- Utilizar HTTPS.
- Proteger os tokens e credenciais de autenticação.
- Utilizar tokens temporários e de uso único para confirmação e recuperação de senha.
- Não expor informações sensíveis em mensagens de erro ou logs.
- Validar as permissões de acesso no backend.
- Garantir que a renovação da sessão ocorra por meio de requisições autenticadas válidas.
- Utilizar cookies seguros e configurações apropriadas de autenticação quando essa estratégia for adotada no backend.

## 9. Comportamentos da Interface

A interface deverá contemplar os seguintes estados:

### 9.1. Login

- Campos vazios.
- Validação de campos obrigatórios.
- Formato de e-mail inválido.
- Credenciais inválidas.
- Carregamento durante autenticação.
- Login realizado com sucesso.

### 9.2. Cadastro

- Validação de campos obrigatórios.
- Validação de formato de e-mail.
- Validação dos requisitos de senha.
- Divergência entre senha e confirmação.
- E-mail já cadastrado.
- Carregamento durante cadastro.
- Confirmação de cadastro realizado.
- Informação de confirmação de e-mail pendente.

### 9.3. Recuperação de senha

- Validação de e-mail.
- Confirmação de solicitação enviada, sem revelar a existência da conta.
- Token expirado ou inválido.
- Confirmação de alteração de senha.

### 9.4. Sessão

- Sessão ativa.
- Sessão expirada.
- Redirecionamento para login.
- Logout realizado.

## 10. Critérios de Aceite

- [ ] O usuário consegue acessar o sistema com e-mail e senha.
- [ ] O usuário consegue criar uma conta.
- [ ] O sistema valida os dados do cadastro.
- [ ] O usuário consegue confirmar seu endereço de e-mail.
- [ ] Contas com e-mail pendente não conseguem acessar funcionalidades protegidas.
- [ ] O usuário consegue recuperar sua senha.
- [ ] O usuário consegue alterar os dados básicos da conta.
- [ ] A alteração de e-mail exige confirmação do novo endereço.
- [ ] O usuário consegue encerrar a sessão.
- [ ] O sistema protege as telas que exigem autenticação.
- [ ] O sistema renova a sessão a cada requisição autenticada válida.
- [ ] A sessão expira após 120 minutos sem requisições válidas.
- [ ] O sistema impede acesso aos dados de outros usuários.
- [ ] O sistema mantém as credenciais protegidas.
- [ ] A interface apresenta os estados de erro, sucesso e carregamento previstos.

## 11. Etapa inicial com mocks — referência histórica

Na primeira etapa do projeto, a autenticação e os cadastros foram simulados no frontend para validar as telas e a navegação.

Essa etapa foi substituída pela integração com a API. Cadastro, login, confirmação de e-mail e recuperação de senha utilizam o backend; os registros não ficam limitados à memória do navegador.

Mocks e fixtures remanescentes são utilizados apenas pelos testes. Não há migração dos antigos registros demonstrativos do navegador para o banco. A caixa de saída de e-mails de Development é um recurso separado, descrito na seção 3.4, e não significa que a autenticação ou o cadastro sejam fictícios.

## 12. Implementação atual da autenticação

A etapa inicial do backend implementa cadastro, confirmação e reenvio de e-mail, login, renovação e revogação de sessão, recuperação e alteração de senha, consulta de perfil e atualização do nome. A alteração de e-mail permanece fora desta etapa.

Decisões aplicadas nesta etapa:

- Identificadores de usuário da API são `Guid`, preservados pela autenticação Angular. Não há mapeamento para um proprietário fictício; o backend obtém o usuário autenticado e valida a propriedade dos registros.
- A senha deve conter pelo menos 8 caracteres. Não são exigidos tipos específicos de caracteres; recomenda-se uma senha mais longa.
- A sessão expira após 120 minutos sem atividade autenticada. O limite absoluto é configurável e inicia em 30 dias. Não há opção “permanecer conectado” nesta entrega.
- O access token JWT expira em 15 minutos. O refresh token é rotacionado, armazenado como hash e transportado em cookie HttpOnly; operações que usam o cookie validam a origem.
- Em Development, mensagens de e-mail ficam somente em uma caixa de saída em memória, consultável em endpoint restrito ao ambiente. Nenhum provedor de e-mail para homologação ou produção foi definido.
- O aceite das versões dos termos e da política é configuração externa obrigatória e fica registrado com data/hora UTC. As minutas `draft-1` estão em `Docs/Legal/` e foram configuradas somente no ambiente local para testes; não estão aprovadas para usuários reais nem para produção.
- O comportamento de expiração durante execução de treino continua pendente; nesta etapa não existe exceção de sessão para execução.

O Angular utiliza a API para cadastro, login, confirmação e reenvio de e-mail, recuperação e redefinição de senha, renovação de sessão e logout. O access token fica apenas em memória e o refresh token é transportado em cookie HttpOnly. Os módulos de grupos, exercícios, treinos, Home e execução também usam APIs autenticadas.

Os contratos completos e instruções de configuração estão no [README do backend](../../BackEnd/README.md).

## 13. Pendências para revisão conjunta

Os itens abaixo continuam abertos. As configurações locais já realizadas e os comportamentos implementados não substituem as decisões de produto ou operação pendentes.

### Decisões de produto

- Definir se haverá “Permanecer conectado” e, se houver, qual duração terá. A opção não está disponível nesta etapa; o limite absoluto de sessão atual é configurável e inicia em 30 dias.
- Definir o comportamento da expiração por inatividade durante a execução de um treino.
- Definir o fluxo de alteração de e-mail com confirmação, previsto nesta especificação, mas fora do backend inicial.
- Definir se será possível excluir a conta e como serão tratados os dados associados.
- Avaliar a necessidade de autenticação em dois fatores.
- Revisar e aprovar as minutas dos Termos de Uso e da Política de Privacidade, preencher responsável, contatos, vigência e demais itens de revisão, e publicar versões finais.

### Configuração e operação

- Substituir em cada ambiente as versões locais `draft-1` pelos identificadores das versões legais aprovadas. O cadastro responde `503` quando as versões não estão configuradas.
- Escolher e configurar o provedor de envio de e-mail para homologação e produção; atualmente só há caixa de saída em memória em Development.
- Definir armazenamento persistente e compartilhado das chaves ASP.NET Data Protection para validar tokens após reinícios e entre instâncias.
- Definir os segredos, rotação de chaves JWT, issuer, audience, origens CORS e configuração HTTPS/cookies dos ambientes de homologação e produção.
- Avaliar se será necessário endpoint para revogar explicitamente todas as sessões de um usuário; a alteração de senha já revoga as demais sessões.

### Integração Angular

- Integrar telas para consultar/atualizar perfil e alterar senha; os endpoints da API já existem, mas não há interface de conta no Angular.
- Homologar a renovação e a expiração de sessão nos fluxos reais, inclusive durante treinos. As operações dos módulos já fazem chamadas autenticadas; a atualização visual dos cronômetros, por si só, não faz requisições nem mantém a sessão ativa.

---

**Observação:** A integração com a API não encerra as pendências de produto, de interface de conta e de configuração para produção listadas acima.