# Privacidade e dados

O Traduz é um projeto independente de Tuunelis. As traduções precisam de internet. O projeto não opera um servidor intermediário, nem inclui publicidade, telemetria própria ou envio automático de relatórios de erro.

## Ao usar um atalho

O aplicativo usa recursos de acessibilidade do Windows para identificar a seleção. Ele pode consultar localmente o título da janela, o foco, os limites do campo e texto ao redor para conferir a origem e o resultado. A consulta de contexto fica no computador. Campos identificados como senha são bloqueados. A identificação depende do aplicativo de origem. Nunca selecione credenciais ou segredos.

O pedido enviado diretamente à OpenAI inclui o trecho, instruções, modelo, parâmetros, preferências de tradução e os termos do glossário encontrados. Um ajuste de tom pode incluir o original, a primeira versão e versões anteriores. A conferência em português inclui a versão escolhida. O servidor também recebe dados técnicos necessários à conexão. Cancelar interrompe a operação local. Um pedido já transmitido pode ter sido processado ou contabilizado.

O aplicativo solicita `store: false`. A retenção e o tratamento pela OpenAI seguem as regras do serviço e da conta. Consulte a [política de privacidade](https://openai.com/policies/privacy-policy/) e as [condições do login](https://openai.com/policies/sign-in-with-chatgpt-terms/). Em ambiente profissional, confirme com a organização se o aplicativo, a conta e a transferência dos dados são autorizados.

## Conta e plano

A autorização é feita no navegador. O Traduz abre temporariamente um endereço em `127.0.0.1` para receber a resposta. O app solicita identidade, perfil, e-mail, renovação e autorização para chamadas elegíveis. O catálogo vem da conta. As solicitações podem usar o plano ou créditos disponíveis. Consulte [Gerenciar uso](https://chatgpt.com/settings/usage).

Os dados locais ficam em `%LOCALAPPDATA%\Tuunelis\Traduz`.

| Dado | Tratamento |
|---|---|
| Conta, identificador da instalação e tokens | A subpasta `ChatGPT` contém o arquivo de sessão protegido pela DPAPI do usuário do Windows. Outros processos com acesso equivalente ao do usuário podem representar risco. |
| Preferências, atalho, idioma e glossário | Arquivos locais. O glossário usa codificação reversível. Evite termos sigilosos. |
| Tradução, versões, histórico e desfazer | Em memória. A janela aberta conserva o texto. A última tradução pode ser recuperada por até cinco minutos após fechar. O histórico opcional mantém até seis traduções por até cinco minutos. Desfazer também expira em cinco minutos. |
| Diagnóstico | Contadores, tempos e memória da sessão. O aplicativo não cria arquivo de histórico das traduções. |

A substituição automática usa entrada Unicode. **Copiar** grava explicitamente o resultado na área de transferência e pode ativar o histórico ou a sincronização do Windows. O aplicativo de destino pode guardar, sincronizar ou registrar o que for inserido.

## Desconectar e remover

1. Em **Conta ChatGPT**, desconecte cada conta que utiliza. O Traduz tenta revogar a renovação e limpa as credenciais locais da conta. Se a revogação não puder ser confirmada, confira o acesso nas configurações do ChatGPT. O nome da conta pode permanecer para reconexão.
2. Desative a inicialização automática nas preferências. Ela usa o valor `Tuunelis.Traduz` na chave `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`.
3. Selecione **Sair**. Para apagar a configuração e os perfis salvos desta edição, remova a pasta de dados indicada acima e a pasta portátil. Isso não apaga cópias feitas em outros aplicativos, no navegador ou no serviço.
