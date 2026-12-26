# Traduz 1.0.0-rc.6

Candidata de avaliação para Windows x64. O ZIP de teste local não tem assinatura digital. A publicação do binário assinado tem verificação separada.

## Mudanças

- Login próprio no navegador, troca de contas, catálogo de modelos por conta e acesso ao gerenciamento de uso do ChatGPT.
- Preferências com controle de tom, região, contexto, glossário, modelo e esforço. Atalho gravável e comandos extras opcionais.
- Resposta parcial, alteração da seleção antes do envio, mudança de conta e risco de corte bloqueiam a substituição. Se um editor cortar o texto de forma detectável, o painel mostra o resultado completo.
- Pausa de pedidos após aviso de limite do plano. Use **Gerenciar uso** e confira a disponibilidade antes de tentar de novo.
- Sessão e preferências separadas das versões experimentais anteriores. Para testar o atalho padrão, saia de outras cópias do Traduz.

## Validação e limites

O roteiro automatizado combina controles Win32, Chromium via WebView2, entrada simulada, testes de interface em área de trabalho isolada, simulações de conta e respostas. Ele não usa cota da conta.

Na avaliação manual do motor com oito entradas fictícias, as duas primeiras respostas revelaram uma incompatibilidade de cabeçalho. Depois da correção, as seis seguintes terminaram em 1,35 a 2,05 segundos, com mediana de 1,57 segundo, usando GPT-6.2 Sol em esforço baixo. A medição começa com o catálogo carregado, inclui a requisição e a validação do motor e exclui a captura e a atualização do editor. É uma amostra pequena em uma máquina.

A validação em WebView2 não certifica o comportamento de versões específicas do Slack, Teams, Codex ou da Pesquisa do Windows. Controles protegidos, aplicativos elevados e editores que não expõem a seleção podem recusar o atalho. O modelo pode errar idiomas, tom e significado. Sempre revise a tradução, inclusive quando não aparecer um alerta.
