# Privacy and data

[Português](#português) · [Guide](GUIDE.md) · [Security](https://github.com/PedroTuunelis/Traduz/blob/main/SECURITY.md)

Traduz is an independent project by Tuunelis. It has no translation proxy, advertising, first-party telemetry or automatic crash reporting. Practice uses local examples without signing in.

## What leaves your computer

Traduz reads the selection through Windows accessibility services. It can inspect focus, window title, field limits and surrounding text locally to verify the edit. Detected password fields are blocked, but detection depends on the source application. Never select secrets.

Requests go directly to OpenAI with the selected or confirmed text, instructions, model parameters, translation preferences and matching glossary terms. Per-app preferences can affect the target, tone and context included in a request. Revisions may include the original and previous versions. A meaning check includes the chosen translation. The service also receives connection data. Cancellation cannot recall a transmitted request or guarantee that it was free.

Traduz requests `store: false`. This setting alone does not guarantee zero retention. OpenAI's [privacy policy](https://openai.com/policies/privacy-policy/) and [sign-in terms](https://openai.com/policies/sign-in-with-chatgpt-terms/) govern service-side handling. Check your organization's rules before sharing work material.

## Account and local data

Browser sign-in uses a temporary callback on `127.0.0.1`. Access covers identity, profile, email, renewal and eligible requests. The app may fetch available models at startup, after sign-in and in preferences without submitting a translation. A retry is a new request that may use [allowance or credits](https://chatgpt.com/settings/usage).

Under `%LOCALAPPDATA%\Tuunelis\Traduz`, the `ChatGPT` session is protected with Windows user DPAPI. Software running as you may still pose a risk. Settings, per-app profiles, shortcuts, language, practice status and glossary are local. Glossary encoding is reversible. Keep confidential terms out of the glossary.

An open panel holds its text in memory. The last translation can remain available for up to five minutes after closing. Optional searchable history holds up to six translations for up to five minutes in memory. Diagnostics use session counters, timings and memory statistics. Traduz does not write a translation history file.

## Clipboard

The optional clipboard shortcut reads plain text only when invoked. Review the text before clicking **Translate**. The preview remains local until confirmation. The result opens in the panel without pasting. Application matching uses the foreground executable locally, without sending its name or the window title.

If accessibility cannot read the selection, Traduz may send **Ctrl + C** once in a compatible control. An identified password or confirmed empty selection blocks this fallback. Traduz checks the window, focus and fresh copy. If the copy is the only source, you must confirm the entire preview before transmission. If it cannot be displayed in full, the request stops. Results from this fallback open in the panel without replacing the draft. If focus is ambiguous, a matching copy or confirmation and a fresh selection check may be needed.

Recovery can read up to 6,000 UTF-16 units of previous plain text locally for restoration. That previous text is excluded from the recovery request. Incompatible formats or private markers may block copying. If the copy is the only source it remains on the clipboard even after cancellation. With an independently verified match, Traduz may restore plain text if no newer copy intervened. Formatting can be lost. Windows history, sync or clipboard tools can retain copies even after restoration. Editors may store or sync inserted Unicode text.

## Disconnect and remove

1. Disconnect each account in **ChatGPT account**. Traduz attempts to revoke renewal and clears local credentials. If uncertain, check authorized apps in ChatGPT. An account name may remain.
2. Disable startup in preferences to remove the `Tuunelis.Traduz` entry under `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`.
3. Select **Exit**. To clear saved settings and profiles, remove the data folder above and the portable folder. Copies in other apps, browsers or services are separate.

## Português

O Traduz é um projeto independente de Tuunelis. A prática usa exemplos locais sem exigir login. As traduções de outros textos precisam de internet. O projeto não opera um servidor intermediário, nem inclui publicidade, telemetria própria ou envio automático de relatórios de erro.

### Ao usar um atalho

O aplicativo usa recursos de acessibilidade do Windows para identificar a seleção. Ele pode consultar localmente o título da janela, o foco, os limites do campo e texto ao redor para conferir a origem e o resultado. O texto ao redor usado nessa conferência fica no computador. O perfil do executável pode definir destino, tom e contexto enviados como preferências. Campos identificados como senha são bloqueados. A identificação depende do aplicativo de origem. Nunca selecione credenciais ou segredos.

O pedido enviado diretamente à OpenAI inclui o trecho, instruções, modelo, parâmetros, preferências de tradução e os termos do glossário encontrados. Um ajuste de tom pode incluir o original, a primeira versão e versões anteriores. A conferência no idioma principal inclui a versão escolhida. O servidor também recebe dados técnicos necessários à conexão. Cancelar interrompe a operação local. Um pedido já transmitido pode ter sido processado ou contabilizado.

O aplicativo solicita `store: false`. Essa opção, por si só, não garante retenção zero. A retenção e o tratamento pela OpenAI seguem as regras do serviço e da conta. Consulte a [política de privacidade](https://openai.com/policies/privacy-policy/) e as [condições do login](https://openai.com/policies/sign-in-with-chatgpt-terms/). Em ambiente profissional, confirme com a organização se o aplicativo, a conta e a transferência dos dados são autorizados.

### Conta e plano

A autorização é feita no navegador. O Traduz abre temporariamente um endereço em `127.0.0.1` para receber a resposta. O app solicita identidade, perfil, e-mail, renovação e autorização para chamadas elegíveis. O catálogo vem da conta. As solicitações podem usar o plano ou créditos disponíveis. Consulte [Gerenciar uso](https://chatgpt.com/settings/usage).

Ao abrir o Traduz com uma sessão conectada, após o login e nas preferências, o aplicativo pode consultar o catálogo em segundo plano. Essa consulta não envia um trecho para traduzir. Em caso de falha, **Tentar de novo** inicia outro pedido após conferir a seleção. O pedido anterior pode ter sido processado.

Os dados locais ficam em `%LOCALAPPDATA%\Tuunelis\Traduz`.

| Dado | Tratamento |
|---|---|
| Conta, identificador da instalação e tokens | A subpasta `ChatGPT` contém o arquivo de sessão protegido pela DPAPI do usuário do Windows. Outros processos com acesso equivalente ao do usuário podem representar risco. |
| Preferências, perfis por executável, atalhos, idioma, prática e glossário | Arquivos locais, incluindo um marcador para dispensar a prática no próximo início. O glossário usa codificação reversível. Evite termos sigilosos. |
| Tradução, correção, versões e histórico | Em memória. A janela aberta conserva o texto. A última tradução pode ser recuperada por até cinco minutos após fechar. O histórico opcional permite busca e mantém até seis traduções por até cinco minutos. |
| Diagnóstico | Contadores, tempos e memória da sessão. O aplicativo não cria arquivo de histórico das traduções. |

### Área de transferência

O atalho opcional lê o texto simples somente quando acionado. Confira o texto antes de clicar em **Traduzir**. A prévia fica no computador até a confirmação. O resultado abre no painel sem colar. O reconhecimento do aplicativo usa o executável localmente, sem enviar o nome do programa nem o título da janela.

Se o conteúdo atual não puder ser preservado em texto simples, por exemplo por exceder o limite de 6.000 unidades UTF-16, o Traduz não aciona a cópia automática. Se o texto vier apenas da cópia, ele aparece em uma prévia local e só é enviado com sua confirmação. Quando não puder mostrar a prévia inteira, o Traduz interrompe a operação.

A leitura normal usa acessibilidade. Se o controle em foco não disponibilizar a seleção, o atalho pode simular **Ctrl + C** uma vez em controles compatíveis. O Traduz verifica a janela, o controle em foco e a origem da nova cópia. Somente o texto novo e confirmado pode seguir para o serviço de tradução. Essa rota abre o painel e nunca substitui o rascunho. Uma seleção vazia confirmada ou uma senha identificada bloqueia a tentativa.

Se a página e o editor indicarem a mesma seleção, mas o foco continuar em outro grupo, o resultado de **Ctrl + C** precisa corresponder ao trecho. Quando a cópia estiver indisponível, o Traduz pode pedir confirmação local do trecho inteiro. Nesse caso, o envio depende de você repetir o atalho ou clicar em **Traduzir** e de uma nova verificação do trecho. Se outra cópia ou uma mudança de seleção for detectada, a operação é interrompida.

Para restaurar a área de transferência, o Traduz pode ler localmente o texto Unicode anterior de até 6.000 unidades UTF-16. Esse texto anterior não entra no pedido de tradução. Quando só a cópia informa o texto, o Traduz deixa a nova cópia na área de transferência, mesmo se você cancelar. Isso evita restaurar conteúdo por cima de outra cópia recebida do mesmo aplicativo. Quando o texto coincide com uma seleção confirmada de forma independente, o Traduz tenta restaurar o conteúdo anterior em texto simples. A formatação pode se perder ou a nova cópia pode ficar no lugar da anterior. Se detectar outra cópia durante a operação, o Traduz não tenta sobrescrevê-la. Certos formatos de arquivos, imagens e marcas de conteúdo privado impedem a recuperação.

Tanto a cópia de recuperação quanto o botão **Copiar** podem acionar o histórico e a sincronização do Windows ou gerenciadores externos, inclusive se o conteúdo anterior for restaurado. A substituição automática usa entrada Unicode. O aplicativo de destino pode guardar, sincronizar ou registrar o que for inserido.

### Desconectar e remover

1. Em **Conta ChatGPT**, desconecte cada conta que utiliza. O Traduz tenta revogar a renovação e limpa as credenciais locais da conta. Se a revogação não puder ser confirmada, confira o acesso nas configurações do ChatGPT. O nome da conta pode permanecer para reconexão.
2. Desative a inicialização automática nas preferências. Ela usa o valor `Tuunelis.Traduz` na chave `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`.
3. Selecione **Sair**. Para apagar a configuração e os perfis salvos desta edição, remova a pasta de dados indicada acima e a pasta portátil. Isso não apaga cópias feitas em outros aplicativos, no navegador ou no serviço.
