# Peso e Medidas Corporais

**Versão:** 1.1  
**Status:** Implementado no frontend e backend, integrado à API

## 1. Objetivo

Permitir que o usuário registre seu peso e suas medidas corporais, consulte o histórico e acompanhe a evolução ao longo do tempo.

## 2. Medidas disponíveis

A lista é padrão e igual para todos os usuários. Cada medida tem um único valor por registro, sem distinção entre lado direito e esquerdo.

| Medida | Unidade | Campo na API |
|---|---|---|
| Peso | kg | `weightKg` |
| Pescoço | cm | `neckCm` |
| Peitoral | cm | `chestCm` |
| Abdômen | cm | `abdomenCm` |
| Quadril | cm | `hipsCm` |
| Coxa | cm | `thighCm` |
| Bíceps | cm | `bicepsCm` |
| Panturrilha | cm | `calfCm` |

## 3. Registro

- O acesso é feito pelo menu lateral, em **Peso e Medidas**, ou pela ação **Registrar** na Home. A rota é `/medidas`.
- A data vem preenchida com o dia atual e pode ser alterada para uma data anterior. Datas futuras não são aceitas.
- Todas as medidas são opcionais, mas cada registro exige ao menos uma.
- Os valores vão de 0,01 a 999,99, com até duas casas decimais.
- Existe no máximo um registro por usuário em cada data. Para completar ou corrigir um dia já registrado, edite o registro existente.
- A edição abre o formulário abaixo do registro selecionado. Um campo deixado em branco na edição remove aquele valor.
- Não há exclusão de registros nesta versão.

### 3.1. Exame de bioimpedância

No formulário, o campo **Exame de bioimpedância** define o tipo do exame. O único tipo atual é **InBody - MyNutri**; **Sem exame** é o padrão. Ao escolher um tipo, aparecem a seleção do PDF e os campos do exame, que também podem ser digitados.

| Dado | Unidade | Campo em `composition` |
|---|---|---|
| Massa muscular esquelética | kg | `skeletalMuscleKg` |
| Massa de gordura | kg | `bodyFatKg` |
| Gordura corporal | % | `bodyFatPercent` |
| Gordura visceral | nível | `visceralFatLevel` |
| Água corporal | L | `bodyWaterL` |
| Metabolismo basal | kcal | `basalMetabolicRateKcal` |
| Pontuação | pontos | `score` |
| Massa magra: braços, tronco e pernas | kg | `leanRightArmKg`, `leanLeftArmKg`, `leanTrunkKg`, `leanRightLegKg`, `leanLeftLegKg` |

- O PDF é lido no navegador, com até 10 MB e sem senha. O arquivo não é enviado nem guardado; somente os valores salvos vão para a API.
- A leitura apenas preenche o formulário. Nada é gravado até o usuário conferir e salvar.
- Um PDF que não corresponda ao tipo escolhido é recusado. Dados não encontrados ficam vazios e são informados.
- A tela avisa quando água, proteína, minerais e gordura não somam o peso, ou quando o percentual de gordura não corresponde às massas lidas.
- Se a data do exame já tiver registro, o exame é incluído nele e as medidas são mantidas. Um peso diferente já preenchido também é mantido, com a opção de usar o do exame.
- Durante a edição, só é aceito exame da mesma data do registro.
- Um exame exige o peso e ao menos um dado. Escolher **Sem exame** na edição remove o exame ao salvar, com aviso.
- PDFs digitalizados como imagem não são aceitos, pois não há reconhecimento de imagem. O gráfico histórico do PDF não é importado, porque traz valores sem casas decimais.

## 4. Histórico

A tela lista os registros do mais recente ao mais antigo e mostra, em cada data, somente as medidas e os dados de exame informados.

## 5. Evolução na Home

O painel **Evolução de peso e medidas** ocupa a largura da página, abaixo dos treinos e do calendário. Em telas largas, o gráfico fica ao lado dos cartões; no celular, acima deles.

- As abas **Peso e medidas** e **Composição corporal** trocam os dados do gráfico e dos cartões.
- Em **Composição corporal**, **Comparar exames** mostra dois exames lado a lado e a diferença de cada dado, inclusive a massa magra por segmento. Começa pelos dois mais recentes, e o exame inicial é sempre anterior ao final. A diferença de percentuais aparece em pontos percentuais (p.p.).
- O gráfico principal mostra uma medida por vez e começa pela primeira da aba que tiver registros.
- Os cartões mostram todas as medidas da aba, com o valor mais recente, um minigráfico e a variação desde o primeiro registro daquela medida. Selecionar um cartão troca a medida do gráfico principal.
- Passar o mouse, tocar ou usar as setas do teclado no gráfico mostra o valor e a data de cada registro.
- A distância horizontal entre os pontos é proporcional ao tempo entre as datas.
- Registros sem a medida selecionada são ignorados, e não tratados como zero.
- A escala vertical se ajusta aos valores e não começa em zero, para que variações pequenas fiquem visíveis. Cada minigráfico tem escala própria, portanto as inclinações não são comparáveis entre medidas.
- O painel considera todo o histórico e não acompanha o mês do calendário nem o grupo de treino atual.

O peso registrado também é usado na [estimativa de calorias](estimativaCalorias.md) de treinos e cardio.

## 6. Backend

| Método | Endpoint | Resultado |
|---|---|---|
| GET | `/api/body-measurements` | Registros do usuário, do mais recente ao mais antigo |
| GET | `/api/body-measurements/{id}` | Registro próprio; inexistente ou de outro usuário `404` |
| POST | `/api/body-measurements` | `201`; dados inválidos `400`; data já registrada `409` |
| PUT | `/api/body-measurements/{id}` | Substitui a data e todas as medidas; mesmas validações do cadastro |

- O proprietário vem exclusivamente da sessão autenticada.
- `composition` é opcional e contém `examType` (`InBodyMyNutri`) e os dados do exame. No `PUT`, omiti-lo remove o exame, assim como ocorre com as demais medidas.
- `measuredOn` é uma data sem horário (`AAAA-MM-DD`). Como não há fuso por usuário, a API aceita a data que já tenha começado em algum fuso (até UTC+14); a interface limita à data local do navegador.
- A tabela `BodyMeasurements` é criada pela migration `AddBodyMeasurements`. Um índice único por usuário e data impede duplicidade, inclusive em requisições simultâneas. A migration `AddBodyComposition` acrescenta as colunas do exame, sem alterar registros existentes.

## 7. Critérios de aceite

- [x] Registrar peso e medidas, com preenchimento parcial.
- [x] Rejeitar registro vazio, valores inválidos, datas futuras e datas repetidas.
- [x] Corrigir um registro existente.
- [x] Consultar o histórico por data.
- [x] Visualizar na Home a evolução do peso e de todas as medidas.
- [x] Importar o PDF do exame InBody - MyNutri, conferir e salvar.
- [x] Acompanhar a composição corporal na Home e comparar dois exames.
- [x] Impedir acesso a registros de outros usuários.
- [x] Funcionar em computadores, tablets e celulares.
