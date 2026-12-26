# ZIP portátil do Traduz para Windows x64

Este procedimento é para o responsável pela distribuição. O usuário final recebe somente `Traduz.exe`, `GUIA.md`, `PRIVACIDADE.md`, `LICENSE.txt`, `SUPORTE.md` e `NOTAS.md` na raiz do ZIP. Não há instalador, script ou canal automático de atualização nesse pacote.

O script **não assina nem publica**. Ele exige uma cópia já assinada para criar o ZIP e para conferir um ZIP existente. A versão candidata vem de `Versao.cs` e permanece candidata.

## Antes de assinar

1. Use a árvore revisada e os resultados de uma execução completa de `Grafo.ps1 -Meta Pacote`. Confirme o êxito de todas as etapas, inclusive Integridade. Preserve o relatório, o original de `bin\Traduz.exe` dessa execução e seu SHA-256. Registre o hash na aprovação **antes** de enviar uma cópia para assinatura. Uma recompilação pode gerar bytes diferentes.
2. Revise os cinco documentos da raiz, em especial os termos de distribuição e o contato de suporte. Guarde a revisão aprovada junto ao registro do build. A assinatura do executável não cobre os documentos.
3. O titular pode assinar **uma cópia** pelo próprio serviço de assinatura, com um certificado de assinatura de código confiável para o público. Peça Authenticode incorporado, SHA-256 e carimbo de tempo RFC 3161 com SHA-256. No SignTool, os parâmetros correspondentes são `/fd SHA256`, `/tr` com a URL da autoridade e `/td SHA256`. Essa etapa externa pode exigir internet. Nunca copie chaves ou senhas para o projeto.
4. Obtenha de uma fonte independente aprovada o SHA-256 dos bytes DER do certificado público do editor. Se o titular entregou um certificado público em formato DER, use `(Get-FileHash -LiteralPath .\editor.cer -Algorithm SHA256).Hash`. O arquivo deve ser DER binário. O Thumbprint SHA-1 e o hash de um arquivo PEM são valores diferentes. Ao renovar o certificado, aprove a nova impressão digital separadamente.

## Criar e conferir localmente

Use a mesma versão de PowerShell e .NET no Windows nas duas operações. Execute na raiz da árvore aprovada, em disco local fixo, sem links ou redirecionamentos de pasta. No exemplo, as pastas de entrada e saída já existem. Preencha as duas variáveis de hash com os valores do registro de aprovação.

```powershell
$versao = (Get-Item -LiteralPath .\aprovado\Traduz.exe).VersionInfo.ProductVersion
$dados = @{
    Validado          = '.\aprovado\Traduz.exe'
    SHA256Validado    = $hashDoBuildAprovado
    Assinado          = '.\assinado\Traduz.exe'
    CertificadoSHA256 = $hashDoCertificadoAprovado
    Zip               = ".\saida\Traduz-$versao-win-x64-portatil.zip"
}
& .\publicacao\Assinar-Portatil.ps1 -Acao Criar @dados
& .\publicacao\Assinar-Portatil.ps1 -Acao Verificar @dados
```

Para auditar uma cópia recebida, ajuste apenas `$dados.Zip` e execute `Verificar`. Preserve o registro retornado com a versão do PowerShell e do .NET. Compare `SHA256Zip` com o valor aprovado antes de distribuir. Disponibilize esse hash por uma via confiável caso decida publicar. Um hash recebido junto de um ZIP desconhecido, sem outra referência, não confirma sua origem.

## O que um resultado positivo comprova

- O original corresponde ao hash informado. A cópia mantém produto, versão e bytes do build x64, exceto pelo checksum PE, pela entrada da tabela de certificados e pelo bloco de assinatura anexado. O fluxo espera o formato produzido pelo compilador do projeto e um único bloco `WIN_CERTIFICATE` alinhado.
- O Windows aceitou a assinatura incorporada. O verificador exige o certificado aprovado e um carimbo de tempo reconhecido na mesma cadeia. A política usa o cache local para a consulta de revogação, sem baixar dados. Uma cadeia incompleta ou um cache insuficiente pode bloquear a validação. Confira a situação atual da revogação também no ambiente de assinatura. O teste local não garante reputação no SmartScreen.
- O ZIP inteiro coincide com o que a ferramenta gera a partir do EXE assinado e dos documentos da árvore revisada. A ferramenta compara o SHA-256 sem extrair o ZIP recebido. Arquivos extras, alterações, recompressão ou outra implementação de ZIP podem causar divergência. A criação recusa sobrescrever o destino.

O script não executa o aplicativo nem os testes do projeto. A procedência do hash do build, a escolha do editor e a autorização para distribuir permanecem sob responsabilidade de quem aprova a versão.

## Referências da Microsoft

Consulte o [SignTool](https://learn.microsoft.com/windows/win32/seccrypto/signtool), o [formato PE e os campos de Authenticode](https://learn.microsoft.com/windows/win32/debug/pe-format#appendix-a-calculating-authenticode-pe-image-hash), a [política WinVerifyTrust](https://learn.microsoft.com/windows/win32/api/wintrust/nf-wintrust-winverifytrust), as [opções de verificação offline](https://learn.microsoft.com/windows/win32/api/wintrust/ns-wintrust-wintrust_data) e a [identificação do carimbo](https://learn.microsoft.com/windows/win32/api/wintrust/ns-wintrust-crypt_provider_sgnr).
