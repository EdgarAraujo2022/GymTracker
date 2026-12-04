# Política de Privacidade

**Versão:** `draft-1`  
**Status:** Minuta genérica para desenvolvimento; não aprovada para publicação.  
**Responsável pelo tratamento:** `[preencher antes da publicação]`  
**Contato de privacidade:** `[preencher antes da publicação]`  
**Vigência:** `[preencher após revisão]`

> Esta minuta descreve os dados tratados pela implementação inicial e serve para testes locais. Não substitui análise jurídica, definição das bases legais ou publicação de uma política final.

## 1. Dados tratados

Na implementação atual, o Workout Tracker pode tratar:

- Nome e endereço de e-mail fornecidos no cadastro.
- Hash da senha gerado pelo ASP.NET Core Identity. A senha original não é armazenada.
- Situação de confirmação do e-mail e dados técnicos necessários para autenticação.
- Data e hora do aceite e as versões dos Termos de Uso e desta Política de Privacidade.
- Identificador e hash do refresh token, horários de criação, atividade, expiração e revogação da sessão.
- Endereço IP e agente do navegador recebidos durante a criação ou renovação da sessão, para auditoria técnica e segurança.

Os dados de treinos e atividades deverão ser descritos e revisados quando os respectivos módulos forem integrados ao backend.

## 2. Finalidades

Os dados são tratados para criar e administrar contas, confirmar endereços de e-mail, autenticar pessoas usuárias, manter e revogar sessões, permitir recuperação de acesso, registrar o aceite das versões legais e proteger o serviço contra uso indevido.

As bases legais aplicáveis a cada finalidade deverão ser confirmadas antes da publicação desta Política, considerando a legislação e o contexto efetivo do serviço.

## 3. Armazenamento e compartilhamento

No desenvolvimento local, os dados da API são armazenados em PostgreSQL. A infraestrutura, localização de dados e fornecedores dos ambientes de homologação e produção ainda precisam ser definidos.

Em Development, mensagens de confirmação e recuperação ficam temporariamente em uma caixa de saída em memória e não são enviadas a um provedor externo. Um provedor de e-mail para outros ambientes ainda não foi escolhido. Antes de sua contratação, deverão ser documentados o fornecedor e os dados compartilhados.

Dados poderão ser compartilhados quando necessário para operar o serviço ou atender obrigação legal, conforme fornecedores e bases legais que vierem a ser aprovados e informados nesta Política.

## 4. Cookies e autenticação

O backend usa um cookie HttpOnly para transportar o refresh token. O access token JWT é retornado pela API. A sessão tem expiração por 120 minutos de inatividade e limite absoluto configurável, inicialmente 30 dias. Cookies e tokens são utilizados para autenticação e manutenção segura da sessão.

## 5. Retenção e direitos

O prazo definitivo de retenção e o processo de exclusão de contas ainda não foram aprovados. As sessões expiram ou podem ser revogadas; os dados da conta permanecem armazenados até que seja definido e implementado um procedimento de encerramento compatível com as obrigações aplicáveis.

A pessoa usuária poderá encaminhar pedidos relacionados aos seus dados pessoais, como confirmação de tratamento, acesso, correção ou exclusão quando aplicável, pelo contato de privacidade indicado no início deste documento. O responsável e o canal oficial precisam ser preenchidos antes da publicação.

## 6. Segurança

O backend utiliza o hash de senha do ASP.NET Core Identity, mantém refresh tokens como hashes e aplica autenticação, autorização, expiração de sessão e limitação de requisições. A configuração de HTTPS, gestão de segredos e armazenamento persistente das chaves de proteção deverá ser concluída e validada para cada ambiente antes da publicação.

## 7. Alterações e contato

Esta minuta poderá ser atualizada durante a revisão. A versão final deverá indicar como alterações serão comunicadas e quando um novo aceite será solicitado.

Para dúvidas ou solicitações, utilize `[preencher contato oficial de privacidade]`.

## Revisão necessária antes da publicação

- Identificar o responsável pelo tratamento e o canal oficial para solicitações.
- Confirmar bases legais, prazos de retenção e procedimento de exclusão de conta.
- Definir hospedagem, localização, fornecedores e eventuais transferências de dados.
- Identificar o provedor de e-mail e os dados que serão compartilhados com ele.
- Revisar cookies, logs, dados de sessão e os módulos futuros antes de integrá-los.
- Validar o texto com assessoria jurídica e publicar uma versão aprovada.