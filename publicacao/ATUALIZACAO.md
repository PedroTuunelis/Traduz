# Atualizar o Traduz portátil

Use o PowerShell 7.2 ou posterior no Windows x64 e uma cópia confiável de `Atualizar.ps1` e `Editor.ps1` da mesma revisão. Os scripts vêm com os fontes. O ZIP portátil continua contendo apenas o programa e os cinco documentos. Este procedimento é manual e local. Nenhuma etapa baixa, inicia ou publica o Traduz.

## Conferir e aplicar

Use uma pasta dedicada, em disco local fixo, sob seu controle. Ela precisa conter exatamente `Traduz.exe`, `GUIA.md`, `PRIVACIDADE.md`, `LICENSE.txt`, `SUPORTE.md` e `NOTAS.md`. Deixe o ZIP e os scripts fora dela. Evite pastas compartilhadas, sincronizadas ou com permissões especiais. A nova pasta herda as permissões da pasta pai.

Obtenha o SHA-256 do ZIP aprovado e o SHA-256 do certificado público do editor em formato DER por uma via confiável independente do arquivo recebido. Guarde os dois valores. O primeiro protege também os documentos. O segundo identifica o signatário e precisa de nova aprovação se o certificado mudar. Veja [como o pacote é preparado](ASSINATURA.md).

Na raiz dos fontes, ajuste os caminhos e preencha as duas variáveis de hash com os valores aprovados de 64 dígitos hexadecimais. A primeira chamada confere o pacote em uma pasta temporária vizinha e mostra a mudança proposta sem alterar a instalação.

```powershell
$dados = @{
    Pasta = 'C:\Aplicativos\Traduz'
    Zip = 'C:\Pacotes\Traduz-novo-win-x64-portatil.zip'
    SHA256Zip = $hashDoZipAprovado
    CertificadoSHA256 = $hashDoCertificadoAprovado
}
& .\publicacao\Atualizar.ps1 @dados
```

Feche todas as cópias do Traduz pelo menu **Sair**. Deixe a pasta de instalação livre, inclusive em terminais. Para repetir as verificações e aplicar a atualização, execute o comando abaixo e guarde o resultado, em especial `Backup` e `SHA256Anterior`.

```powershell
& .\publicacao\Atualizar.ps1 @dados -Aplicar
```

O caminho do aplicativo permanece o mesmo. Preferências, conta e atalhos ficam fora da troca. O script usa o mesmo mutex do aplicativo e recusa a aplicação se detectar uma instância aberta. Ele só aceita uma versão posterior, comparando o campo de produto por ordem semântica. Por exemplo, `1.0.0-rc.10` sucede `1.0.0-rc.9` e precede `1.0.0`.

Uma RC local sem assinatura pode ser a instalação de origem se você já confia nela. A versão nova sempre exige Authenticode incorporado aceito pelo Windows, carimbo de tempo e certificado aprovado. A validação usa o [cache local do Windows](https://learn.microsoft.com/windows/win32/api/wintrust/ns-wintrust-wintrust_data). Se faltarem dados de confiança ou revogação, a atualização pode ser recusada. O ZIP de teste local não serve para atualizar. O script recusa links, entradas extras ou repetidas e nomes fora da lista. Os limites são 24 MiB para o ZIP, 16 MiB para o executável e 1 MiB por documento.

## Recuperar a versão anterior

O script prepara a nova pasta ao lado da original. Em seguida [renomeia as pastas no mesmo volume](https://learn.microsoft.com/dotnet/api/system.io.directory.move), preserva a anterior como `Traduz.backup-<id>` e compara os hashes dos dois conjuntos de arquivos. Se a segunda troca ou a conferência falhar, tenta restaurar e conferir a anterior.

As duas movimentações não formam uma operação atômica. Em caso de interrupção, confira a pasta `.backup-<id>` correspondente à tentativa antes de abrir o app. Para reverter manualmente, feche o Traduz, confira o SHA-256 do executável do backup com o registro anterior ou com a cópia original confiável, renomeie a versão nova para outro nome livre se ela estiver presente e devolva à pasta de backup o nome original. Preserve ambas em caso de dúvida. Não execute uma pasta `.preparo-<id>`. A reversão dos arquivos não desfaz mudanças nos dados externos que uma versão nova já aberta possa ter feito.

## Testes locais

Após compilar o executável sem assinatura com `Build.ps1`, execute `./publicacao/Testar-Atualizacao.ps1`. O teste cria cópias temporárias e cobre recusas, ordenação das versões, troca de pastas, backup e reversão induzida. Ele não acessa a instalação pessoal nem precisa de certificado ou rede. A validação completa de uma atualização válida requer um pacote posterior assinado pelo editor aprovado.
