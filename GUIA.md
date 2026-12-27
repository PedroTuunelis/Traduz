# Traduz · Guia rápido

O Traduz funciona na bandeja do Windows x64, perto do relógio. Requer .NET Framework 4.8, internet e uma conta elegível do ChatGPT. Leia [Privacidade](PRIVACIDADE.md) antes de usar textos de trabalho.

## Primeira tradução

1. Extraia todos os arquivos do ZIP para uma pasta permanente. Abra **Traduz.exe**. O pacote identificado como **teste-local** é uma compilação de avaliação sem assinatura. Se o Windows ou a empresa bloquear o aplicativo, consulte a TI.
2. Clique em **Continuar com ChatGPT** e autorize no navegador. Revise a conta e o plano. Você pode consumir franquia ou créditos. Consulte **Gerenciar uso**.
3. Experimente a simulação inicial ou abra **Praticar atalho** no menu perto do relógio. Ela usa frases prontas e não consome cota. **Voltar** permite repetir e **Esc** sai a qualquer momento.
4. Escolha um destino no menu. As opções iniciais são espanhol e inglês. Para trocar o atalho, clique na tecla no topo do menu, pressione a nova combinação e salve. Se outra cópia já estiver aberta, use o ícone dessa cópia.
5. Selecione uma frase fictícia como “Dá para mudar a reunião para sexta?” e aperte **Insert** ou seu atalho personalizado. Solte a tecla e mantenha a seleção até o resultado. Revise antes de enviar.

Em **Preferências → Idiomas**, escolha o idioma principal, os dois idiomas secundários e clique em **Salvar**. Se escolher um idioma que já está em outra posição, o Traduz troca os dois de lugar. A bandeja permite alternar entre os dois destinos sem abrir as preferências.

Textos no idioma principal vão para o secundário ativo. Textos em qualquer outro idioma vão para o principal. Por exemplo, com francês como principal e japonês selecionado, uma frase em francês vai para japonês e uma mensagem em alemão vai para francês. A detecção de palavras isoladas ou de frases multilíngues pode ser ambígua.

As 13 opções são português brasileiro, espanhol, inglês, francês, alemão, italiano, chinês simplificado, japonês, coreano, russo, árabe, hindi e holandês.

- **Rascunho** · Em campo editável confirmado, o app tenta substituir apenas a seleção, uma única vez. A entrada automática é limitada a uma linha de até 512 unidades UTF-16, tanto no original quanto no resultado. Certos caracteres ocupam duas unidades.
- **Leitura** · Mensagens recebidas, trechos com várias linhas e destinos incertos vão para o painel, desde que a seleção esteja confirmada. O máximo da entrada normal é 6.000 unidades UTF-16. Se o aplicativo não expõe o trecho à acessibilidade do Windows, o Traduz interrompe a operação.
- **Revisão** · Use **Ajustar** no aviso ou **Última tradução** na bandeja. No painel, abra **Ajustes** para ver os tons. Escolha Natural, Profissional, Informal, Direto ou Outra versão. Use as setas para rever as versões. **Corrigir original** mostra uma revisão no idioma de origem. **Copiar original** recupera o texto selecionado. As mudanças aparecem destacadas em textos curtos. Clique em **Copiar** para usar a escolhida. Os ajustes preservam seu rascunho.
- **Recuperação** · Se o app detectar que só parte do texto entrou, escolha **Copiar original** para recuperar o rascunho ou copie a versão completa. Confira o campo antes de substituir qualquer coisa.

Se o Windows só identificar a janela, o Traduz procura o controle interno com foco. Em aplicativos compatíveis, se a leitura falhar, ele pode usar **Ctrl + C** automaticamente para recuperar o trecho e mostrar a tradução no painel. A cópia pode entrar no histórico do Windows. A restauração do texto anterior é limitada e pode perder formatação. Consulte [Privacidade](PRIVACIDADE.md).

Se aparecer uma amostra com **Confirmar**, confira o trecho selecionado. Repita o atalho ou clique em **Traduzir** para ver a tradução no painel. **Esc** cancela. Isso pode acontecer se o foco estiver fora do editor e a cópia automática não estiver disponível.

## Um atalho global

**Insert** traduz a seleção. Se você já escolheu outra combinação, o Traduz mantém a preferência. Clique na tecla no topo do menu para trocar ou restaurar o padrão. Em teclados sem Insert, experimente **Ctrl + Shift + E**.

Enquanto o Traduz estiver ativo com Insert, a tecla sozinha deixa de alternar a sobrescrita em editores. Para liberar a tecla, pause o Traduz ou escolha outra combinação. **Ctrl + Insert** e **Shift + Insert** continuam disponíveis.

Use **Cancelar** ou **Esc** antes que a escrita comece. Para desfazer uma substituição, use a função Desfazer do editor. Para revisar uma tradução que saiu do idioma principal, escolha **Conferir** no painel. O comando mostra o idioma de retorno da versão aberta.

## Personalização e saída

O padrão é Natural, espanhol neutro e GPT-6.2 Sol com esforço baixo. Se o plano não disponibilizar essa combinação, selecione uma combinação oferecida em **Preferências**. O glossário aceita termos a preservar, um por linha, até 600 caracteres. Use **Última tradução** ou **Retomar** se clicar fora do painel. O histórico opcional mantém até seis itens recentes.

**Diagnóstico** separa as traduções pelo ChatGPT das reutilizadas em memória. A mediana representa o tempo central. O p95 indica o tempo em que 95% dos resultados do grupo ficam prontos ou menos. A consulta ao catálogo e o início da resposta fazem parte do tempo do motor.

**Pausar** libera o atalho. **Sair** encerra o aplicativo e mantém a conta conectada. Para encerrar o acesso, use **Conta ChatGPT → Desconectar**. Antes de mover ou remover a pasta, desative a inicialização com o Windows. Para apagar os dados, siga [Privacidade](PRIVACIDADE.md).

Consulte [Suporte](SUPORTE.md) para situações de erro e [Notas](NOTAS.md) para os limites conhecidos.
