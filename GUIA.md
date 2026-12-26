# Traduz · Guia rápido

O Traduz funciona na bandeja do Windows x64, perto do relógio. Requer .NET Framework 4.8, internet e uma conta elegível do ChatGPT. Leia [Privacidade](PRIVACIDADE.md) antes de usar textos de trabalho.

## Primeira tradução

1. Extraia todos os arquivos do ZIP para uma pasta permanente. Abra **Traduz.exe**. O pacote identificado como **teste-local** é uma compilação de avaliação sem assinatura. Se o Windows ou a empresa bloquear o aplicativo, consulte a TI.
2. Clique em **Continuar com ChatGPT** e autorize no navegador. Revise a conta e o plano. Você pode consumir franquia ou créditos. Consulte **Gerenciar uso**.
3. Experimente a simulação inicial ou abra **Praticar atalho** no menu perto do relógio. Ela usa frases prontas e não consome cota. **Voltar** permite repetir e **Esc** sai a qualquer momento.
4. Escolha espanhol ou inglês no menu. Para trocar a combinação, clique no atalho no topo do menu, pressione a nova combinação e salve. Se outra cópia já estiver aberta, use o ícone dessa cópia.
5. Selecione uma frase fictícia como “Dá para mudar a reunião para sexta?” e aperte **Alt + E**. Solte as teclas e mantenha a seleção até o resultado. Revise antes de enviar.

O texto em português vai para o idioma escolhido. Os demais idiomas vão para português brasileiro. Uma palavra isolada ou uma frase multilíngue pode ser ambígua.

- **Rascunho** · Em campo editável confirmado, o app tenta substituir apenas a seleção, uma única vez. A entrada automática é limitada a uma linha de até 512 unidades UTF-16, tanto no original quanto no resultado. Certos caracteres ocupam duas unidades.
- **Leitura** · Mensagens recebidas, trechos com várias linhas e destinos incertos vão para o painel, desde que a seleção esteja confirmada. O máximo da entrada normal é 6.000 unidades UTF-16. Se o aplicativo não expõe o trecho à acessibilidade do Windows, o Traduz interrompe a operação.
- **Revisão** · Use **Ajustar** ou **Última tradução** para rever versões. Escolha Natural, Profissional, Informal, Direto ou Outra versão. O tom inicial já aparece na primeira versão. As mudanças aparecem destacadas em textos curtos. Clique em **Copiar** para usar a escolhida. Os ajustes preservam seu rascunho.
- **Recuperação** · Se o app detectar que só parte do texto entrou, escolha **Copiar original** para recuperar o rascunho ou copie a versão completa. Confira o campo antes de substituir qualquer coisa.

Se o Windows só identificar a janela, o Traduz procura o controle interno com foco. Em aplicativos compatíveis, se a leitura falhar, ele pode usar **Ctrl + C** automaticamente para recuperar o trecho e mostrar a tradução no painel. A cópia pode entrar no histórico do Windows. A restauração do texto anterior é limitada e pode perder formatação. Consulte [Privacidade](PRIVACIDADE.md).

Se aparecer uma amostra com **Confirmar**, confira o trecho selecionado. Repita o atalho ou clique em **Traduzir** para ver a tradução no painel. **Esc** cancela. Isso pode acontecer se o foco estiver fora do editor e a cópia automática não estiver disponível.

## Atalhos

| Atalho | Ação |
|---|---|
| Alt + E | Traduz a seleção. Personalizável. |
| Esc ou Cancelar | Cancela enquanto a escrita ainda não começou. |
| Ctrl + Alt + F6 | Traz o painel aberto ou recolhido para o teclado, se a combinação estiver disponível. |
| Alt + ← ou → | Troca de versão no painel em foco. |
| Ctrl + Shift + C | Copia a versão selecionada com o painel em foco. |
| Ctrl + R | Confere em português uma versão em espanhol ou inglês no painel. |

**Extras opcionais** em Preferências usam Ctrl + Alt junto com F7 para espanhol, F8 para inglês, F9 para corrigir o texto no idioma original e F10 para restaurar o original. Para restaurar, selecione a última tradução inserida e confirmada no mesmo campo sem outras mudanças, em até cinco minutos. Se o campo não permitir essa conferência, use o desfazer do editor.

## Personalização e saída

O padrão é Natural, espanhol neutro e GPT-6.2 Sol com esforço baixo. Se o plano não disponibilizar essa combinação, selecione uma combinação oferecida em **Preferências**. O glossário aceita termos a preservar, um por linha, até 600 caracteres. Use **Última tradução** ou **Retomar** se clicar fora do painel. O histórico opcional mantém até seis itens recentes.

**Diagnóstico** separa as traduções pelo ChatGPT das reutilizadas em memória. A mediana representa o tempo central. O p95 indica o tempo em que 95% dos resultados do grupo ficam prontos ou menos. A consulta ao catálogo e o início da resposta fazem parte do tempo do motor.

**Pausar** libera o atalho. **Sair** encerra o aplicativo e mantém a conta conectada. Para encerrar o acesso, use **Conta ChatGPT → Desconectar**. Antes de mover ou remover a pasta, desative a inicialização com o Windows. Para apagar os dados, siga [Privacidade](PRIVACIDADE.md).

Consulte [Suporte](SUPORTE.md) para situações de erro e [Notas](NOTAS.md) para os limites conhecidos.
