# Traduz

Trabalhe na raiz Git deste projeto. O aplicativo é WinForms em C# 5 e .NET Framework 4.8 para Windows x64. Leia README.md e CONTRIBUTING.md para localizar os componentes e escolher os testes. Consulte PRODUCT.md e DESIGN.md para mudanças de produto e interface.

## Arquivos

- Mantenha os fontes do aplicativo e os scripts de compilação na raiz. Use tests/ para testes, docs/ para imagens da documentação e publicacao/ para distribuição.
- Grave compilados em bin/ e relatórios em resultados-*/. Preserve uma única árvore de desenvolvimento. Mantenha contas, credenciais, dados de uso e instaladores fora do Git.
- O material do comercial fica em comercial/ quando disponível. Respeite os arquivos ignorados pelo Git. Trabalhe com cópias de edição e preserve os originais.

## Rotina do Codex nesta cópia

Estas instruções de sincronização se aplicam à cópia com `git config --local --bool traduz.sincronizar` igual a `true`. Um pedido específico do usuário tem prioridade. O agente principal cuida do Git. Subagentes não fazem commits ou envios por conta própria.

1. Antes de editar, confira raiz, branch e `git status -sb`. Se a main estiver limpa, atualize a referência de origin e incorpore atualizações apenas por avanço direto. Preserve edições locais e nunca descarte trabalho para sincronizar.
2. Salve na pasta do projeto. Em tarefas de leitura, planejamento ou revisão sem implementação, não crie commits. Para alterações concluídas, confira o diff, faça testes proporcionais e resolva falhas da tarefa. Não use contas ou créditos reais em testes sem autorização.
3. Ao concluir cada tarefa de edição na main, faça automaticamente um commit descritivo em português somente das alterações da tarefa. Selecione arquivos ou trechos explicitamente. Não use adição indiscriminada, não misture trabalho alheio nem inclua arquivos ignorados. Revise o conteúdo preparado e confira espaços com `git -c core.whitespace=cr-at-eol diff --cached --check`. Se solicitado apenas local, use `git -c traduz.apenasLocal=true commit`. Se solicitado sem commit, respeite.
4. O gancho local post-commit envia commits do Codex para a main privada de PedroTuunelis/Traduz. Verifique o resultado comparando `git rev-parse HEAD` com `git ls-remote origin refs/heads/main`. Se uma falha de conexão deixar o último commit da tarefa pendente, confira o histórico e tente `git hook run post-commit` quando a conexão voltar. Não force envios, não reescreva o histórico e não envie commits pendentes de outra origem.
5. Informe o que ficou salvo localmente e o que foi confirmado no GitHub. Sinalize conflitos ou pendências. Sincronizar não autoriza publicar releases, tornar o projeto público ou enviar arquivos a outras pessoas.
