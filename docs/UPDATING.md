# Verify and update Traduz / Atualizar o Traduz portátil

[Verify / Conferir](#verify-before-opening--confira-antes-de-abrir) · [Update / Atualizar](#update-an-existing-installation--atualizar-uma-instalação) · [Recovery / Recuperação](#recover-a-previous-build--recuperar-a-versão-anterior) · [Release process / Distribuição](SIGNING.md)

**UNSIGNED / SEM ASSINATURA DIGITAL** · `Traduz-1.0.0-win-x64-portatil-sem-assinatura.zip`

## Verify before opening / Confira antes de abrir

The [v1.0.0 portable ZIP](https://github.com/PedroTuunelis/Traduz/releases/tag/v1.0.0) contains build `1.0.0.17`. The `1.0.0.18` file version in the current source is a local build. Check **About Traduz** before updating.

O [ZIP portátil da v1.0.0](https://github.com/PedroTuunelis/Traduz/releases/tag/v1.0.0) contém a compilação `1.0.0.17`. A versão de arquivo `1.0.0.18` do código atual é uma compilação local. Confira **Sobre o Traduz** antes de atualizar.

Obtain the approved ZIP hash through an independent trusted channel. `SHA256SUMS.txt` lists both the portable and source ZIPs. A matching hash alone cannot authenticate the publisher. Never bypass Windows warnings. If the file or reference is in doubt, stop. For a first install, verify the portable ZIP, then extract all six files into a new dedicated folder. The sources are for building or running reviewed scripts.

Obtenha o hash aprovado por uma via independente e confiável. `SHA256SUMS.txt` lista os dois ZIPs, portátil e fontes. Um hash coincidente por si só não identifica o editor. Respeite os avisos do Windows. Na dúvida, pare. Para a primeira instalação, confira o ZIP portátil e extraia os seis arquivos em uma pasta nova e exclusiva. Os fontes servem para compilar ou usar os scripts revisados.

```powershell
$zip = 'C:\Pacotes\Traduz-1.0.0-win-x64-portatil-sem-assinatura.zip'
$hash = Read-Host 'Approved ZIP SHA-256 / SHA-256 aprovado do ZIP'
if ($hash -notmatch '\A[0-9a-f]{64}\z' -or (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash -ne $hash) {
    throw 'STOP / PARE — SHA-256'
}
```

To check `Traduz-1.0.0-fontes.zip`, repeat with its own path and approved hash **before** trusting its scripts. Keep `$zip` and `$hash` set to the portable ZIP and its hash for the update below. For signed builds also verify the embedded Authenticode signature, approved certificate and timestamp.

Para conferir `Traduz-1.0.0-fontes.zip`, repita com o caminho e o hash próprios **antes** de confiar nos scripts. Para a atualização abaixo, mantenha `$zip` e `$hash` com os dados do ZIP portátil. Em distribuições assinadas, confira também a assinatura Authenticode incorporada, o certificado aprovado e o carimbo.

## Update an existing installation / Atualizar uma instalação

The commands below use the [current source layout](../scripts/Update.ps1). If you extracted the original v1.0.0 source ZIP, follow the [instructions for that tag](https://github.com/PedroTuunelis/Traduz/blob/v1.0.0/publicacao/ATUALIZACAO.md) instead. The script paths differ.

Os comandos abaixo usam a [estrutura atual do código](../scripts/Update.ps1). Se você extraiu o ZIP original dos fontes da v1.0.0, siga as [instruções daquela tag](https://github.com/PedroTuunelis/Traduz/blob/v1.0.0/publicacao/ATUALIZACAO.md). Os caminhos dos scripts são diferentes.

Use PowerShell 7.2 or later on Windows x64. Run from a trusted source checkout containing `scripts/Update.ps1` and `scripts/Publisher.ps1`. Keep the ZIP and scripts outside the installed folder. Use a private directory on a fixed local drive containing only `Traduz.exe`, `GUIA.md`, `PRIVACIDADE.md`, `LICENSE.txt`, `SUPORTE.md` and `NOTAS.md`. The replacement folder inherits permissions from its parent. Avoid shared or synced locations. The updater runs locally without starting Traduz or requiring administrator rights.

Use o PowerShell 7.2 ou posterior no Windows x64 e uma cópia confiável de `scripts/Update.ps1` e `scripts/Publisher.ps1` da mesma revisão. Os scripts vêm com os fontes. O ZIP portátil continua contendo apenas o programa e os cinco documentos. Este procedimento é manual e local. Nenhuma etapa baixa, inicia ou publica o Traduz.

Use uma pasta dedicada, em disco local fixo, sob seu controle. Ela precisa conter exatamente `Traduz.exe`, `GUIA.md`, `PRIVACIDADE.md`, `LICENSE.txt`, `SUPORTE.md` e `NOTAS.md`. Deixe o ZIP e os scripts fora dela. Evite pastas compartilhadas, sincronizadas ou com permissões especiais. A nova pasta herda as permissões da pasta pai.

### Preview an unsigned update / Simular atualização sem assinatura

For an **unsigned** installation and an unsigned update, use the portable ZIP’s path and verified hash from above. Adjust `Pasta` to your installation folder and run the block from the source root. The updater refuses to replace a signed executable with an unsigned file. A failed signature check never enables unsigned mode automatically.

Na raiz dos fontes, ajuste `Pasta` para a pasta da sua instalação. Com o caminho e o hash do portátil conferidos acima, use o comando a seguir apenas se a instalação e o pacote novo forem ambos sem assinatura. O script bloqueia a troca de uma instalação com assinatura incorporada por uma sem assinatura. Falhas no fluxo assinado nunca ativam essa alternativa.

```powershell
$dados = @{
    Pasta = 'C:\Aplicativos\Traduz'
    Zip = $zip
    SHA256Zip = $hash
    AceitarSemAssinatura = $true
}
.\scripts\Update.ps1 @dados
```

### Preview a signed update / Simular atualização assinada

Use this block **instead** for a signed package. Replace the example path with the actual ZIP path. Supply the independently approved ZIP hash and the approved signing certificate’s SHA-256 in DER format. Check the new certificate separately if the publisher rotates it.

Para a modalidade assinada, use somente este segundo bloco. Obtenha o SHA-256 do ZIP aprovado e o SHA-256 do certificado público do editor em formato DER por uma via confiável independente do arquivo recebido. Guarde os dois valores. O primeiro protege também os documentos. O segundo identifica o signatário e precisa de nova aprovação se o certificado mudar. Veja [como o pacote é preparado](SIGNING.md).

Na raiz dos fontes, ajuste os caminhos e preencha as duas variáveis de hash com os valores aprovados de 64 dígitos hexadecimais. A primeira chamada confere o pacote em uma pasta temporária vizinha e mostra a mudança proposta sem alterar a instalação.

```powershell
$dados = @{
    Pasta = 'C:\Aplicativos\Traduz'
    Zip = 'C:\Pacotes\Traduz-1.0.0-win-x64-portatil.zip'
    SHA256Zip = $hashDoZipAprovado
    CertificadoSHA256 = $hashDoCertificadoAprovado
}
& .\scripts\Update.ps1 @dados
```

### Apply and keep the backup / Aplicar e guardar o backup

Both commands above only preview the change. Review the paths, `BuildAnterior`, `BuildNovo`, `SHA256Zip` and `AssinaturaVerificada`. An unsigned update can advance from file version 1.0.0.16 to 1.0.0.17 within product version 1.0.0. Signed updates require a higher public version. Quit all copies of Traduz, leave the directory in all terminals, then run the following command using **only the selected** `$dados`. Keep `Backup` and `SHA256Anterior` from the result.

Os dois comandos acima só conferem e mostram o plano. Confira caminhos, versões, `SHA256Zip` e `AssinaturaVerificada`. Feche todas as cópias do Traduz pelo menu **Sair**. Deixe a pasta de instalação livre, inclusive em terminais. Para repetir as verificações e aplicar a atualização, execute o comando abaixo com os dados da modalidade escolhida e guarde o resultado, em especial `Backup` e `SHA256Anterior`.

```powershell
& .\scripts\Update.ps1 @dados -Aplicar
```

The app keeps the same path. Settings, shortcuts and account data are stored separately. A running instance blocks the update. Signed packages require an embedded Authenticode signature, a timestamp and the approved certificate. Missing Windows trust or revocation data can block verification. Both paths reject links, duplicate entries and unexpected files. Size limits are 24 MiB per ZIP, 16 MiB for the executable and 1 MiB per document.

O caminho do aplicativo permanece o mesmo. Preferências, conta e atalhos ficam fora da troca. O script usa o mesmo mutex do aplicativo e recusa a aplicação se detectar uma instância aberta. Ele compara a versão pública por ordem semântica. Por exemplo, `1.0.0-rc.10` sucede `1.0.0-rc.9` e precede `1.0.0`. Somente no modo sem assinatura, uma mesma versão pública admite avanço da versão interna, como de `1.0.0.16` para `1.0.0.17`.

No fluxo assinado, a versão nova exige Authenticode incorporado aceito pelo Windows, carimbo de tempo e certificado aprovado. A validação usa o [cache local do Windows](https://learn.microsoft.com/windows/win32/api/wintrust/ns-wintrust-wintrust_data). Se faltarem dados de confiança ou revogação, a atualização pode ser recusada. Nos dois fluxos, use apenas o ZIP portátil aprovado. O script recusa links, entradas extras ou repetidas e nomes fora da lista. Os limites são 24 MiB para o ZIP, 16 MiB para o executável e 1 MiB por documento.

## Recover a previous build / Recuperar a versão anterior

The updater verifies both directories and attempts rollback if the swap fails. A power loss can interrupt it. Quit Traduz before recovery. Match the backup EXE’s SHA-256 against `SHA256Anterior`, rename the new folder to a free name if present and restore the backup’s original folder name. Keep both copies if unsure. Never run a `.preparo-` directory. Restoring these files does not undo any changes a newer app has already made to your settings or account data.

O script prepara a nova pasta ao lado da original. Em seguida [renomeia as pastas no mesmo volume](https://learn.microsoft.com/dotnet/api/system.io.directory.move), preserva a anterior como `Traduz.backup-<id>` e compara os hashes dos dois conjuntos de arquivos. Se a segunda troca ou a conferência falhar, tenta restaurar e conferir a anterior.

As duas movimentações não formam uma operação atômica. Em caso de interrupção, confira a pasta `.backup-<id>` correspondente à tentativa antes de abrir o app. Para reverter manualmente, feche o Traduz, confira o SHA-256 do executável do backup com o registro anterior ou com a cópia original confiável, renomeie a versão nova para outro nome livre se ela estiver presente e devolva à pasta de backup o nome original. Preserve ambas em caso de dúvida. Não execute uma pasta `.preparo-<id>`. A reversão dos arquivos não desfaz mudanças nos dados externos que uma versão nova já aberta possa ter feito.

## Offline tests / Testes locais

After building with `Build.ps1`, run `.\scripts\Test-Update.ps1`. It previews an unsigned update, checks rejection cases and simulates backup and rollback in temporary directories. A successful signed update still requires a newer build with the approved signature.

Após compilar o executável sem assinatura com `Build.ps1`, execute `.\scripts\Test-Update.ps1`. O teste confere o plano sem assinatura, recusas, ordenação das versões, troca de pastas, backup e reversão induzida em cópias temporárias. Ele não acessa a instalação pessoal nem precisa de certificado ou rede. Para comprovar o sucesso do fluxo assinado, é preciso um pacote posterior assinado pelo editor aprovado.
