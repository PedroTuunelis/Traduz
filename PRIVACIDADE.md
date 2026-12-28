# Privacidade e dados

O Traduz é um projeto independente de Tuunelis. As traduções precisam de internet. O projeto não opera um servidor intermediário, nem inclui publicidade, telemetria própria ou envio automático de relatórios de erro.

## Ao usar um atalho

O aplicativo usa recursos de acessibilidade do Windows para identificar a seleção. Ele pode consultar localmente o título da janela, o foco, os limites do campo e texto ao redor para conferir a origem e o resultado. A consulta de contexto fica no computador. Campos identificados como senha são bloqueados. A identificação depende do aplicativo de origem. Nunca selecione credenciais ou segredos.

O pedido enviado diretamente à OpenAI inclui o trecho, instruções, modelo, parâmetros, preferências de tradução e os termos do glossário encontrados. Um ajuste de tom pode incluir o original, a primeira versão e versões anteriores. A conferência no idioma principal inclui a versão escolhida. O servidor também recebe dados técnicos necessários à conexão. Cancelar interrompe a operação local. Um pedido já transmitido pode ter sido processado ou contabilizado.

O aplicativo solicita `store: false`. A retenção e o tratamento pela OpenAI seguem as regras do serviço e da conta. Consulte a [política de privacidade](https://openai.com/policies/privacy-policy/) e as [condições do login](https://openai.com/policies/sign-in-with-chatgpt-terms/). Em ambiente profissional, confirme com a organização se o aplicativo, a conta e a transferência dos dados são autorizados.

## Conta e plano

A autorização é feita no navegador. O Traduz abre temporariamente um endereço em `127.0.0.1` para receber a resposta. O app solicita identidade, perfil, e-mail, renovação e autorização para chamadas elegíveis. O catálogo vem da conta. As solicitações podem usar o plano ou créditos disponíveis. Consulte [Gerenciar uso](https://chatgpt.com/settings/usage).

Ao abrir o Traduz com uma sessão conectada, após o login e nas preferências, o aplicativo pode consultar o catálogo em segundo plano. Essa consulta não envia um trecho para traduzir. A prática usa textos fictícios locais. Em caso de falha, **Tentar de novo** inicia outro pedido após conferir a seleção. O pedido anterior pode ter sido processado.

Os dados locais ficam em `%LOCALAPPDATA%\Tuunelis\Traduz`.

| Dado | Tratamento |
|---|---|
| Conta, identificador da instalação e tokens | A subpasta `ChatGPT` contém o arquivo de sessão protegido pela DPAPI do usuário do Windows. Outros processos com acesso equivalente ao do usuário podem representar risco. |
| Preferências, atalho, idioma, prática e glossário | Arquivos locais, incluindo um marcador para dispensar a prática no próximo início. O glossário usa codificação reversível. Evite termos sigilosos. |
| Tradução, correção, versões e histórico | Em memória. A janela aberta conserva o texto. A última tradução pode ser recuperada por até cinco minutos após fechar. O histórico opcional mantém até seis traduções por até cinco minutos. |
| Diagnóstico | Contadores, tempos e memória da sessão. O aplicativo não cria arquivo de histórico das traduções. |

## Cópia de recuperação

Se o conteúdo atual não puder ser preservado em texto simples, por exemplo por exceder o limite de 6.000 unidades UTF-16, o Traduz não aciona a cópia automática. Se o texto vier apenas da cópia, ele aparece em uma prévia local e só é enviado com sua confirmação. Quando não puder mostrar a prévia inteira, o Traduz interrompe a operação.

A leitura normal usa acessibilidade. Se o controle em foco não disponibilizar a seleção, o atalho pode simular **Ctrl + C** uma vez em controles compatíveis. O Traduz verifica a janela, o controle em foco e a origem da nova cópia. Somente o texto novo e confirmado pode seguir para o serviço de tradução. Essa rota abre o painel e nunca substitui o rascunho. Uma seleção vazia confirmada ou uma senha identificada bloqueia a tentativa.

Se a página e o editor indicarem a mesma seleção, mas o foco continuar em outro grupo, o resultado de **Ctrl + C** precisa corresponder ao trecho. Quando a cópia estiver indisponível, o Traduz pode pedir confirmação local do trecho inteiro. Nesse caso, o envio depende de você repetir o atalho ou clicar em **Traduzir** e de uma nova verificação do trecho. Se outra cópia ou uma mudança de seleção for detectada, a operação é interrompida.

Para restaurar a área de transferência, o Traduz pode ler localmente o texto Unicode anterior de até 6.000 unidades UTF-16. Esse texto anterior não entra no pedido de tradução. Quando só a cópia informa o texto, o Traduz deixa a nova cópia na área de transferência, mesmo se você cancelar. Isso evita restaurar conteúdo por cima de outra cópia recebida do mesmo aplicativo. Quando o texto coincide com uma seleção confirmada de forma independente, o Traduz tenta restaurar o conteúdo anterior em texto simples. A formatação pode se perder ou a nova cópia pode ficar no lugar da anterior. Se detectar outra cópia durante a operação, o Traduz não tenta sobrescrevê-la. Certos formatos de arquivos, imagens e marcas de conteúdo privado impedem a recuperação.

Tanto a cópia de recuperação quanto o botão **Copiar** podem acionar o histórico e a sincronização do Windows ou gerenciadores externos, inclusive se o conteúdo anterior for restaurado. A substituição automática usa entrada Unicode. O aplicativo de destino pode guardar, sincronizar ou registrar o que for inserido.

## Desconectar e remover

1. Em **Conta ChatGPT**, desconecte cada conta que utiliza. O Traduz tenta revogar a renovação e limpa as credenciais locais da conta. Se a revogação não puder ser confirmada, confira o acesso nas configurações do ChatGPT. O nome da conta pode permanecer para reconexão.
2. Desative a inicialização automática nas preferências. Ela usa o valor `Tuunelis.Traduz` na chave `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`.
3. Selecione **Sair**. Para apagar a configuração e os perfis salvos desta edição, remova a pasta de dados indicada acima e a pasta portátil. Isso não apaga cópias feitas em outros aplicativos, no navegador ou no serviço.
