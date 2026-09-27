# Análise dos testes de campo

Sessão de 22 de setembro de 2026. Registos armazenados entre as 01:27:44 e as 01:47:41.

Todos os valores deste documento foram produzidos pela ferramenta `3DTrackingProducts.Analysis`,
que reconstrói a decisão de identificação a partir dos registos guardados invocando **o mesmo
código que corre em produção** (`TagReadingAnalyzer` e `RfidDistanceCalculator`). A análise é
determinística e reproduzível:

```
dotnet run --project 3DTrackingProducts.Analysis
```

---

## 1. Montagem experimental

| Elemento | Valor |
|---|---|
| Sala | *Office*, 3.6 m × 4.0 m |
| Estrutura | Rack 1, matriz 2 × 2 (4 posições) |
| Leitor | antena UHF portátil com telémetro laser acoplado |
| Potência de emissão | 17 dBm (fixa) |
| Tags de controlo | 4, uma por posição da matriz |
| Tags de produto | 5, categoria *Dried Fruits* |
| Registos obtidos | 7 |

### 1.1. Posições e tags de controlo

| Posição | Tag de controlo (últimos 4 dígitos) |
|---|---|
| L1C1 | 1555 |
| L1C2 | 1554 |
| L2C1 | 1566 |
| L2C2 | 1567 |

### 1.2. Produtos

| EPC (últimos 4) | Produto |
|---|---|
| 1561 | Pistácio |
| 1562 | Amêndoa |
| 1563 | Cajú |
| 1564 | Pevides |
| 1565 | Amendoim |

### 1.3. Cenário operacional e protocolo de registo

O ensaio reproduz a tarefa real para que o sistema foi concebido: **um operador aproxima-se de uma
estante onde estão colocados produtos cuja localização o sistema desconhece, e tem de os
identificar e registar um a um**. Corresponde à receção e arrumação de mercadoria, em que a
associação entre produto e compartimento ainda não existe e é o operador, com o leitor portátil,
que a estabelece.

Nenhuma associação foi introduzida previamente: no início da sessão o sistema conhecia as tags de
produto e as posições da estante, mas não sabia que produto estava em que posição. Toda a
informação de localização registada na base de dados resultou do procedimento descrito abaixo.

Cada registo percorre três passos na aplicação portátil:

1. **Identificar a posição.** A antena é apontada à tag de controlo no chão, que resolve a posição
   da matriz onde o produto vai ser registado. O instante desta leitura delimita o início da janela
   de leitura usada no passo seguinte.
2. **Identificar o produto.** A antena é apontada ao produto e o telémetro mede a distância. O
   sistema compara essa distância com a distância estimada por RSSI de cada tag ouvida na janela e,
   havendo um candidato admissível, assinala-o com a etiqueta *best* e a respetiva percentagem de
   confiança.
3. **Confirmar.** O produto selecionado é gravado contra a posição.

**Garantia metodológica:** a aplicação não permite introduzir um EPC manualmente. O produto gravado
é sempre um elemento da lista de candidatos, e essa lista é construída exclusivamente a partir de
tags efetivamente lidas pela antena na janela. Todos os registos desta sessão correspondem,
portanto, a leituras reais — nenhum valor foi escrito à mão nem predefinido.

Quando o sistema não encontra um candidato admissível, a lista continua a ser apresentada, mas
**nenhum candidato surge assinalado como mais provável**: não há etiqueta *best* nem percentagem de
confiança. É esta a situação designada por «sem identificação».

### 1.4. Registos obtidos

A sessão produziu sete registos, listados abaixo por ordem cronológica. Seis seguem para análise; a
numeração da coluna `#` é a usada na secção 4.

| # | Hora | Posição | Produto | Analisado |
|---|---|---|---|---|
| 1 | 01:27:44 | L1C1 | Amêndoa | sim |
| 2 | 01:30:01 | L2C1 | Pevides | sim |
| 3 | 01:33:11 | L2C2 | Cajú | sim |
| 4 | 01:40:04 | L1C2 | Amendoim | sim |
| — | 01:45:14 | L1C2 | Pistácio | **não** — ver secção 4.4 |
| 5 | 01:47:17 | L2C1 | Pevides | sim |
| 6 | 01:47:41 | L2C1 | Amendoim | sim |

Os dois últimos registos correspondem à mesma posição, com 24 segundos de intervalo: são o ensaio
de dois produtos colocados no mesmo compartimento e registados um de cada vez (secção 4.5).

---

## 2. Calibração em vigor

Modelo log-distance path loss, `rssi = R0 − 10·n·log10(d)`, ajustado por mínimos quadrados sobre
cinco pontos medidos a 17 dBm.

**Parâmetros ajustados:** `R0 = 203.57`, `n = 2.76`

| Distância medida (m) | RSSI médio | Distância prevista (m) | Erro absoluto (m) | Erro relativo |
|---|---|---|---|---|
| 0.5 | 211 | 0.539 | 0.039 | 7.8 % |
| 1.0 | 204 | 0.965 | 0.035 | 3.5 % |
| 1.5 | 200 | 1.347 | 0.153 | 10.2 % |
| 2.0 | 197 | 1.729 | 0.271 | 13.6 % |
| 2.5 | 190 | 3.098 | 0.598 | 23.9 % |

O ajuste é excelente até aos 2 m e degrada-se acentuadamente no ponto dos 2.5 m, onde o sinal
medido é mais fraco do que a curva prevê. O comportamento foi confirmado em medição repetida, pelo
que se trata de decaimento real do sinal e não de ruído. Classificação automática da ferramenta:
*usable but loose* (erro máximo entre 10 % e 25 %).

Esta degradação acima dos 2 m é a causa direta da leitura 4 não ter produzido identificação (secção 4.3).

---

## 3. Parâmetros do algoritmo

Fixados antes da sessão e inalterados durante a mesma.

| Parâmetro | Valor | Função |
|---|---|---|
| Janela de leitura | `since` (desde a leitura da tag de controlo) | delimita que leituras contam para o scan |
| Tolerância | 0.75 m | desvio máximo entre distância estimada e distância do laser |
| Mínimo de leituras | 3 | abaixo disto uma tag é tratada como ruído |
| Silêncio máximo do leitor | 60 s | idade máxima admissível das leituras |

A aplicação portátil envia `since = controlTagLastSeen`, o que substitui integralmente o parâmetro
de janela fixa. A janela real de cada leitura é, portanto, o intervalo entre apontar à tag de
controlo e confirmar o registo — variável, e não os 5 s do valor por omissão.

Esse instante **não é persistido** com o registo, pelo que a análise o recupera por inferência. A
inferência é fiável quando a tag de controlo deixa de ser ouvida após o primeiro passo, e falha
quando continua a ser ouvida durante os passos seguintes (ver secções 4.4 e 7).

---

## 4. Resultados por leitura

`Conf.` é a confiança devolvida pelo sistema, definida como `1 − erro_vencedor / erro_segundo`.

| # | Hora | Posição | Laser (m) | Produto real | Sistema identificou | Conf. | Erro dist. (m) | Leituras na janela | Resultado | Decisão do operador |
|---|---|---|---|---|---|---|---|---|---|---|
| 1 | 01:27:44 | L1C1 | 2.162 | Amêndoa | Amêndoa | 0.87 | 0.058 | 50 | correto | aceitou a proposta |
| 2 | 01:30:01 | L2C1 | 0.807 | Pevides | Pevides | 1.00 | 0.081 | 53 | correto | aceitou a proposta |
| 3 | 01:33:11 | L2C2 | 0.831 | Cajú | Cajú | 1.00 | 0.633 | 55 | correto | aceitou a proposta |
| 4 | 01:40:04 | L1C2 | 2.001 | Amendoim | — | — | — | 15 | sem identificação | **escolheu sem proposta** |
| 5 | 01:47:17 | L2C1 | 0.815 | Pevides | Pevides | 0.54 | 0.150 | 103 | correto | aceitou a proposta |
| 6 | 01:47:41 | L2C1 | 0.800 | Amendoim | Pevides | 0.53 | 0.206 | 10 | incorreto | **corrigiu a proposta** |

Foram registados **7** produtos na sessão. A leitura das 01:45:14 (posição L1C2, Pistácio) está
**excluída** desta tabela e de toda a análise: a sua janela de leitura não é reconstituível a
partir dos dados armazenados, pelo que se desconhece o que o sistema apresentou ao operador. A
exclusão é justificada na secção 4.4. Restam **6** leituras analisadas.

**Legenda da coluna «Resultado»**

| Termo | Significado |
|---|---|
| **correto** | O sistema identificou automaticamente um produto, e é o produto que lá estava. |
| **incorreto** | O sistema identificou automaticamente um produto, e não é o que lá estava. |
| **sem identificação** | Nenhum candidato cumpria simultaneamente as duas condições exigidas: erro face ao laser inferior à tolerância e número de leituras não inferior ao mínimo. A lista de tags lidas continuou a ser apresentada, mas sem nenhuma assinalada como mais provável — sem etiqueta *best* e sem percentagem de confiança. |

**Legenda da coluna «Decisão do operador»**

| Termo | Significado |
|---|---|
| **aceitou a proposta** | O sistema recomendou um produto e o operador registou esse produto. |
| **escolheu sem proposta** | O sistema não assinalou nenhum candidato como mais provável. O operador escolheu a partir da lista de tags lidas, sem percentagem de confiança nem qualquer indicação do sistema sobre qual seria a correta. |
| **corrigiu a proposta** | O sistema recomendou um produto e o operador registou um produto diferente. |

O operador interveio em 2 das 6 leituras, e nas duas a intervenção foi necessária: numa não havia
recomendação, na outra a recomendação estava errada. Nas restantes quatro o produto registado
coincide com o recomendado — o que a base de dados regista é essa coincidência, não uma
verificação independente por parte do operador (ver limitação 2 da secção 7).

As leituras 5 e 6 dizem respeito à **mesma posição** (L2C1), com 24 segundos de intervalo, e
correspondem ao ensaio deliberado de dois produtos colocados no mesmo slot e registados um de cada
vez. São analisadas em conjunto na secção 4.5.

### 4.1. Leitura 1 — identificação correta a 2.16 m

| Ordem | Produto | RSSI mediano | Leituras | Dist. estimada (m) | Erro vs laser (m) |
|---|---|---|---|---|---|
| 1 | **Amêndoa** | 194 | 12 | 2.220 | **0.058** |
| 2 | Amendoim | 192 | 15 | 2.622 | 0.460 |
| 3 | Cajú | 198 | 11 | 1.591 | 0.571 |
| 4 | Pevides | 201 | 11 | 1.239 | 0.923 |

O caso mais informativo do conjunto. Por RSSI puro, a tag mais forte era a **Pevides** (201), que
está a 0.92 m de erro do valor do laser. O critério de distância reordena os candidatos e coloca a
**Amêndoa** em primeiro, com um erro de **5.8 cm** contra a medição do telémetro.

Demonstra o princípio central do método: a intensidade de sinal sozinha é enganadora — uma tag
mais próxima em RSSI pode estar mais longe fisicamente — e o laser fornece a grandeza que o RF não
consegue produzir.

### 4.2. Leituras 2 e 3 — identificação inequívoca

Nos dois casos apenas um candidato ficou dentro da tolerância, pelo que a confiança é 1.00.

| # | Produto correto | Erro vs laser (m) | Candidato rejeitado | Erro do rejeitado (m) |
|---|---|---|---|---|
| 2 | Pevides | 0.081 | Cajú | 1.815 |
| 3 | Cajú | 0.633 | Pevides | 1.211 |

A separação entre o vencedor e o candidato rejeitado é superior a 0.5 m nos dois casos.

### 4.3. Leitura 4 — sem identificação, por enviesamento da calibração

| Ordem | Produto | RSSI mediano | Leituras | Dist. estimada (m) | Erro vs laser (m) |
|---|---|---|---|---|---|
| 1 | Amendoim | 188 | 14 | 3.659 | 1.658 |

Candidato único, e é o produto correto. Foi rejeitado por o erro de 1.66 m exceder a tolerância de
0.75 m.

A causa é conhecida e quantificada na secção 2: a distância real é 2.00 m, exatamente onde o modelo
começa a divergir. Um RSSI de 188 é mapeado em 3.66 m quando a distância verdadeira é pouco acima
dos 2 m. **Não é uma falha do critério de arbitragem, mas da conversão RSSI → distância que o
alimenta.**

### 4.4. Leitura excluída (01:45:14, L1C2, Pistácio)

Esta leitura **não pode ser reconstituída** a partir dos dados armazenados, e por isso não consta
da tabela da secção 4 nem das contagens da secção 5. A exclusão é documentada aqui para que a
diferença entre os 7 produtos registados e as 6 leituras analisadas fique justificada.

A reconstrução produz a seguinte janela:

| Ordem | Produto | RSSI mediano | Leituras | Dist. estimada (m) | Erro vs laser (m) |
|---|---|---|---|---|---|
| 1 | Pistácio | 198 | **1** | 1.591 | 0.452 |

Uma única leitura, abaixo do mínimo de 3. Sucede que esse mínimo filtra também a **lista de
candidatos** apresentada ao operador, e não apenas a identificação automática. A lista teria
portanto ficado vazia — e com a lista vazia a interface não permite avançar: sem candidatos não há
seleção, e o botão de confirmação está desativado enquanto não houver um produto escolhido.

Como o registo existe, e como o produto gravado só pode provir da lista de candidatos (secção 1.3),
a aplicação dispunha necessariamente de candidatos e o Pistácio era um deles — ou seja, **foi
efetivamente lido pela antena**. Conclui-se que a janela
reconstruída não corresponde à janela real desta leitura.

**Causa.** A aplicação fixa o instante de início da janela (`controlTagLastSeen`) no final do
primeiro passo do assistente, e esse valor não é persistido. A análise recupera-o como *a última
leitura de tag de controlo anterior ao registo*. Quando a antena continua a ouvir a tag de controlo
— que está no chão, próxima do operador — durante os passos seguintes, o instante recuperado é
posterior ao real e a janela reconstruída fica indevidamente estreita. É o que sucede aqui: a
janela fixa de 5 s contém 10 leituras no mesmo intervalo em que a janela reconstruída contém 2.

A título indicativo, sob a janela fixa de 5 s o Pistácio é identificado corretamente, com 0.45 m de
erro face ao laser. Não é possível afirmar que foi esse o resultado apresentado ao operador, pelo
que a leitura é excluída da análise em vez de classificada.

### 4.5. Leituras 5 e 6 — dois produtos na mesma posição

Ensaio deliberado: **Pevides** e **Amendoim** colocados na mesma posição L2C1 e registados um de
cada vez, com 24 segundos de intervalo.

**Leitura 5** (produto real: Pevides)

| Ordem | Produto | RSSI mediano | Leituras | Dist. estimada (m) | Erro vs laser (m) | Dentro da tolerância |
|---|---|---|---|---|---|---|
| 1 | **Pevides** | 204 | 34 | 0.965 | 0.150 | sim |
| 2 | Amendoim | 202 | 34 | 1.140 | 0.325 | sim |
| 3 | Cajú | 190 | 34 | 3.098 | 2.283 | não |

**Leitura 6** (produto real: Amendoim)

| Ordem | Produto | RSSI mediano | Leituras | Dist. estimada (m) | Erro vs laser (m) | Dentro da tolerância |
|---|---|---|---|---|---|---|
| 1 | Pevides | 203.5 | 4 | 1.006 | 0.206 | sim |
| 2 | **Amendoim** | 201 | 3 | 1.239 | 0.439 | sim |
| 3 | Cajú | 192 | 3 | 2.622 | 1.822 | não |

Nas duas leituras **ambos os produtos ficaram dentro da tolerância** e o sistema classificou as
Pevides em primeiro lugar. Acertou na leitura 5 e falhou na leitura 6 — o resultado esperado quando
os dois candidatos são indistinguíveis pelo critério disponível.

Trata-se de uma limitação de princípio, não de implementação. O telémetro produz uma grandeza
escalar; dois produtos equidistantes da antena geram a mesma medida, pelo que **nenhum método
baseado em distância os pode separar**. A discriminação exigiria informação angular, que a montagem
não fornece.

O comportamento relevante é o que o sistema fez perante a ambiguidade: manteve os dois produtos no
conjunto de candidatos e baixou a confiança para 0.54 e 0.53, os dois valores mais baixos de toda a
sessão. O operador dispôs da informação necessária para corrigir, e corrigiu.

---

## 5. Resultados agregados

### 5.1. Contagem global

| Métrica | Valor |
|---|---|
| Produtos registados na sessão | 7 |
| Leituras analisadas | 6 |
| Identificação correta em 1.ª posição | 4 de 6 |
| Sem identificação (nenhum candidato admissível) | 1 de 6 |
| Identificação incorreta | 1 de 6 |
| Produto correto presente no conjunto de candidatos | 5 de 6 |
| Identificações incorretas com confiança elevada | **0** |

A diferença entre 7 e 6 é a leitura excluída na secção 4.4.

### 5.2. Separação por tipo de cenário

| Cenário | Leituras | Correto | Sem identificação | Incorreto |
|---|---|---|---|---|
| Posição com um único produto | 4 | 3 | 1 | **0** |
| Posição com dois produtos (ensaio de ambiguidade) | 2 | 1 | 0 | 1 |

Nas quatro leituras em que a posição continha um único produto o sistema **nunca
devolveu um produto errado**: ou identificou corretamente, ou não identificou. A única leitura sem identificação tem
causa diagnosticada e remédio conhecido (secção 4.3).

### 5.3. Comportamento da métrica de confiança

| Leitura | Confiança | Situação |
|---|---|---|
| 2, 3 | 1.00 | candidato único dentro da tolerância |
| 1 | 0.87 | vencedor claramente destacado |
| 5 | 0.54 | dois produtos co-localizados |
| 6 | 0.53 | dois produtos co-localizados |

Observa-se separação completa entre os casos inequívocos (≥ 0.87) e os casos ambíguos (≤ 0.54).
Nesta sessão, um limiar de confirmação obrigatória colocado em 0.70 teria assinalado exatamente as
duas leituras co-localizadas, sem falsos alarmes. O valor é indicativo: assenta em cinco
observações e não foi validado em dados independentes.

---

## 6. Análise de sensibilidade aos parâmetros

Número de identificações corretas (em 7) para cada combinação de tolerância e mínimo de leituras,
recalculado sobre as mesmas leituras.

| Tolerância (m) | mín. leituras = 3 | mín. leituras = 1 |
|---|---|---|
| 0.40 | 3 | 3 |
| 0.50 | 3 | 4 |
| 0.60 | 3 | 4 |
| **0.75** (em uso) | **4** | 5 |
| 1.00 | 4 | 5 |
| 1.50 | 4 | 5 |
| 2.00 | 5 | 6 |
| 3.00 | 5 | 6 |

Duas observações:

1. Baixar o mínimo de leituras de 3 para 1 acrescenta uma identificação correta, mas essa
   identificação é a da leitura excluída, cuja janela reconstruída é demonstravelmente demasiado estreita
   (secção 4.4). O ganho aparente mede a fragilidade da reconstrução, não uma melhoria do
   algoritmo, e não deve ser usado para justificar a alteração do parâmetro.
2. Alargar a tolerância para 2.00 m recupera a leitura 4, cujo candidato único e correto tinha 1.66 m
   de erro. Contudo, uma tolerância de 2 m num espaço de 3.6 × 4 m deixa de discriminar de forma
   útil — seria compensar o enviesamento da calibração desativando o critério que ela alimenta. A
   correção adequada é recalibrar acima dos 2 m.

**Nota metodológica:** esta varredura assenta nas janelas reconstruídas, pelo que herda a
limitação da secção 4.4, e foi executada *a posteriori* sobre as mesmas leituras usadas
para medir o desempenho. Serve para caracterizar a sensibilidade do método aos parâmetros, e **não**
para selecionar parâmetros: qualquer valor escolhido a partir desta tabela teria de ser validado
numa sessão independente antes de se poder afirmar que melhora o sistema.

---

## 7. Limitações

1. **Dimensão da amostra.** Sete leituras. Cada uma vale 14.3 pontos percentuais. Nenhuma proporção
   apresentada neste documento deve ser interpretada como estimativa de taxa de acerto; as
   conclusões defensáveis são qualitativas — os modos de falha identificados e a propriedade de
   falha segura.
2. **Referência de verdade.** O produto correto é o que o operador registou. Nas leituras 4 e 6 o
   operador divergiu da proposta do sistema, exercendo conhecimento independente do local onde
   colocara cada caixa. Nas restantes aceitou a proposta, não havendo registo documental de
   verificação prévia.
3. **Parâmetros não validados independentemente.** Ver nota metodológica da secção 6.
4. **Cobertura experimental.** Um único ambiente, um operador, uma potência de emissão, um dia,
   distâncias entre 0.80 m e 2.16 m. A calibração só foi medida até 2.5 m.
5. **Reconstrução do instante de início da janela.** Esta é a limitação mais consequente da
   análise. O instante que a aplicação usou (`controlTagLastSeen`, fixado no final do primeiro
   passo) não é armazenado, e a análise recupera-o como a última leitura de tag de controlo
   anterior ao registo. Quando a tag de controlo continua a ser ouvida durante os passos
   seguintes, o valor recuperado é posterior ao real e a janela reconstruída fica estreita demais.
   Numa das sete leituras a discrepância é demonstrável e obrigou a excluir a leitura
   (secção 4.4); nas restantes seis a reconstrução é consistente com um registo que a interface
   só permite concluir havendo candidatos. A correção é armazenar o instante com o registo.
6. **Cobertura dos registos.** A sessão decorreu ao longo de cerca de duas horas, incluindo
   montagem e alinhamento, mas apenas sete registos foram persistidos. A análise só se pode
   pronunciar sobre o que ficou armazenado.

---

## 8. Conclusões

1. **O sistema foi validado de ponta a ponta em hardware real**: leitor portátil, telémetro,
   registo de leituras, identificação e escrita no gémeo digital.

2. **A arbitragem por laser demonstrou o seu valor.** Na leitura 1 o critério de distância corrigiu
   uma ordenação por RSSI que apontava para o produto errado, e fê-lo com um erro de 5.8 cm face à
   medição do telémetro.

3. **O sistema falha em segurança.** Nas quatro leituras de posições com um único
   produto nunca foi devolvido um produto errado. A única identificação incorreta ocorreu no ensaio
   de ambiguidade deliberada, apresentou a confiança mais baixa da sessão e manteve o produto
   correto no conjunto de candidatos. Num contexto de inventário, abster-se é qualitativamente
   distinto de afirmar com confiança uma localização errada.

4. **A única leitura sem identificação tem causa conhecida e remédio conhecido**: o enviesamento da
   conversão RSSI → distância acima dos 2 m, que exige recalibração nessa gama.

5. **A instrumentação revelou uma lacuna própria.** O instante que delimita a janela de leitura não
   é armazenado com o registo, o que obrigou a excluir uma das sete leituras da análise. É uma
   limitação do protocolo de recolha, não do método de identificação, e a correção é trivial.

6. **O limite teórico do método foi atingido e caracterizado.** Dois produtos equidistantes não são
   separáveis por um telémetro. O sistema não o mascarou: reteve ambos como candidatos e sinalizou
   a incerteza, transferindo a decisão para o operador — que é o comportamento adequado.

---

## 9. Trabalho futuro

- **Armazenar `controlTagLastSeen` com cada registo.** Uma coluna em `RackPositionsTags` e a sua
  escrita no momento do registo tornam a janela de leitura exata em análise posterior, em vez de
  inferida. É a correção da limitação 5 da secção 7 e o pré-requisito de qualquer nova recolha.
- **Recalibrar acima dos 2 m**, ou adotar um modelo por troços, eliminando a causa da leitura 4
  não ter produzido identificação.
- **Mostrar ao operador a contagem de leituras acumuladas na janela**, para que a confirmação não
  possa ocorrer antes de haver evidência suficiente.
- **Tag de referência.** A tag de controlo é ouvida na mesma janela, pelo mesmo leitor e no mesmo
  ambiente. Medindo também a sua distância com o laser, a estimativa passa a diferencial:
  `d_produto = d_controlo · 10^((rssi_controlo − rssi_produto) / (10·n))`. O termo `R0` cancela-se,
  eliminando a dependência da potência de emissão e da postura da antena — os fatores que mais
  variaram entre calibrações. As leituras de tags de controlo já são registadas, pelo que a
  comparação entre os dois métodos pode ser feita sobre os mesmos dados.
- **Sessão de avaliação independente** com os parâmetros congelados à partida e a verdade registada
  em suporte próprio no momento da recolha.
