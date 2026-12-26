#requires -Version 5.1
# Apenas valida a assinatura externa e prepara ou confere o pacote.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidateSet('Criar','Verificar')][string]$Acao,
    [Parameter(Mandatory)][string]$Validado,
    [Parameter(Mandatory)][ValidatePattern('\A[0-9A-Fa-f]{64}\z')][string]$SHA256Validado,
    [Parameter(Mandatory)][string]$Assinado,
    [Parameter(Mandatory)][ValidatePattern('\A[0-9A-Fa-f]{64}\z')][string]$CertificadoSHA256,
    [Parameter(Mandatory)][string]$Zip
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
Add-Type -AssemblyName System.IO.Compression

function Get-ArquivoLocal([string]$Caminho) {
    $local = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Caminho)
    if ($local -notmatch '^[a-zA-Z]:\\[^:]+$' -or
        [IO.DriveInfo]::new([IO.Path]::GetPathRoot($local)).DriveType -ne 'Fixed') {
        throw 'Use arquivos em um disco local fixo.'
    }
    $item = $local
    while ($item) {
        if ((Test-Path -LiteralPath $item) -and
            (([IO.File]::GetAttributes($item) -band [IO.FileAttributes]::ReparsePoint) -ne 0)) {
            throw "Link ou ponto de nova analise recusado em $item."
        }
        $item = [IO.Path]::GetDirectoryName($item)
    }
    return $local
}

function Get-Soma([byte[]]$Dados) {
    $sha = [Security.Cryptography.SHA256]::Create()
    try { return [BitConverter]::ToString($sha.ComputeHash($Dados)).Replace('-','') }
    finally { $sha.Dispose() }
}

# O compilador x64 gera uma imagem PE32+ alinhada. O SignTool pode atualizar
# CheckSum e Certificate Table e acrescentar um WIN_CERTIFICATE ao final.
function Assert-MesmoBuild([byte[]]$Original, [byte[]]$Copia) {
    $pe = [BitConverter]::ToInt32($Original, 0x3c)
    $opcional = $pe + 24
    $tabela = $opcional + 112 + 4 * 8
    if ([BitConverter]::ToUInt16($Original, 0) -ne 0x5a4d -or
        [BitConverter]::ToUInt32($Original, $pe) -ne 0x4550 -or
        [BitConverter]::ToUInt16($Original, ($pe+4)) -ne 0x8664 -or
        [BitConverter]::ToUInt16($Original, $opcional) -ne 0x20b -or
        [BitConverter]::ToUInt64($Original, $tabela) -ne 0 -or $Original.Length % 8) {
        throw 'O original deve ser o build Traduz x64 sem assinatura.'
    }
    $inicio = [BitConverter]::ToUInt32($Copia, $tabela)
    $tamanho = [BitConverter]::ToUInt32($Copia, ($tabela+4))
    if ($inicio -ne $Original.Length -or $tamanho -lt 8 -or $tamanho % 8 -or
        ($inicio + $tamanho) -ne $Copia.Length -or
        [BitConverter]::ToUInt32($Copia, $inicio) -ne $tamanho -or
        [BitConverter]::ToUInt16($Copia, ($inicio+4)) -ne 0x200 -or
        [BitConverter]::ToUInt16($Copia, ($inicio+6)) -ne 2) {
        throw 'Assinatura Authenticode ausente ou tabela de certificados inesperada.'
    }
    $imagem = [byte[]]::new($Original.Length)
    [Array]::Copy($Copia, $imagem, $imagem.Length)
    [Array]::Copy($Original, ($opcional+64), $imagem, ($opcional+64), 4)
    [Array]::Clear($imagem, $tabela, 8)
    if ((Get-Soma $imagem) -ne $SHA256Validado) { throw 'O EXE assinado diverge do build validado.' }
}

# Get-AuthenticodeSignature nao permite exigir cache local. Consulte o
# assinante e o carimbo da mesma cadeia que o Windows acabou de validar.
function Assert-Editor([string]$Caminho) {
    if (-not ('TraduzPublicacao.WinTrust' -as [type])) {
        Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
namespace TraduzPublicacao {
    public static class WinTrust {
        [StructLayout(LayoutKind.Sequential)] struct FileInfo {
            public int size;
            public IntPtr path, file, subject;
        }
        [StructLayout(LayoutKind.Sequential)] struct TrustData {
            public int size;
            public IntPtr policy, sip;
            public int ui, revocation, choice;
            public IntPtr info;
            public int action;
            public IntPtr state, url;
            public int flags, context;
            public IntPtr settings;
        }
        [StructLayout(LayoutKind.Sequential)] struct Signer {
            public int size, timeLow, timeHigh, count;
            public IntPtr chain;
            public int type;
            public IntPtr signer;
            public int error, counters;
            public IntPtr counterSigners, context;
        }
        [DllImport("wintrust.dll")] static extern int WinVerifyTrust(IntPtr hwnd, ref Guid id, ref TrustData data);
        [DllImport("wintrust.dll")] static extern IntPtr WTHelperProvDataFromStateData(IntPtr state);
        [DllImport("wintrust.dll")] static extern IntPtr WTHelperGetProvSignerFromChain(IntPtr data, int index, bool counter, int subIndex);

        static Signer ReadSigner(IntPtr data, bool counter) {
            IntPtr p = WTHelperGetProvSignerFromChain(data, 0, counter, 0);
            if (p == IntPtr.Zero) throw new Exception("Assinante ou carimbo ausente.");
            Signer s = (Signer)Marshal.PtrToStructure(p, typeof(Signer));
            if (s.error != 0 || s.count < 1 || s.chain == IntPtr.Zero ||
                (counter && (s.type & 0x10) == 0))
                throw new Exception("Assinante ou carimbo invalido.");
            return s;
        }
        public static byte[] Certificate(string path) {
            Guid id = new Guid("00AAC56B-CD44-11D0-8CC2-00C04FC295EE");
            FileInfo file = new FileInfo { size = Marshal.SizeOf(typeof(FileInfo)) };
            TrustData d = new TrustData { size = Marshal.SizeOf(typeof(TrustData)),
                ui = 2, choice = 1, action = 1,
                // CACHE_ONLY_URL_RETRIEVAL, REVOCATION_CHECK_CHAIN_EXCLUDE_ROOT, DISABLE_MD2_MD4
                flags = 0x1000 | 0x80 | 0x2000 };
            try {
                file.path = Marshal.StringToHGlobalUni(path);
                d.info = Marshal.AllocHGlobal(file.size);
                Marshal.StructureToPtr(file, d.info, false);
                int result = WinVerifyTrust(new IntPtr(-1), ref id, ref d);
                if (result != 0) throw new Exception("Authenticode offline falhou (0x" + result.ToString("X8") + ").");
                IntPtr data = WTHelperProvDataFromStateData(d.state);
                if (data == IntPtr.Zero) throw new Exception("Cadeia Authenticode ausente.");
                Signer signer = ReadSigner(data, false);
                ReadSigner(data, true);
                // Os primeiros campos de CRYPT_PROVIDER_CERT sao cbStruct e pCert.
                IntPtr cert = Marshal.ReadIntPtr(signer.chain, IntPtr.Size);
                using (var leaf = new System.Security.Cryptography.X509Certificates.X509Certificate2(cert))
                    return leaf.RawData;
            } finally {
                if (d.state != IntPtr.Zero) {
                    d.action = 2;
                    WinVerifyTrust(new IntPtr(-1), ref id, ref d);
                }
                Marshal.FreeHGlobal(d.info);
                Marshal.FreeHGlobal(file.path);
            }
        }
    }
}
'@
    }
    $der = [TraduzPublicacao.WinTrust]::Certificate($Caminho)
    if ((Get-Soma $der) -ne $CertificadoSHA256) { throw 'Certificado diferente do editor aprovado.' }
}

function New-Pacote([byte[]]$Exe) {
    $itens = [ordered]@{ 'Traduz.exe' = $Exe }
    foreach ($nome in 'GUIA.md','PRIVACIDADE.md','LICENSE.txt','SUPORTE.md','NOTAS.md') {
        $arquivo = Get-ArquivoLocal (Join-Path $raiz $nome)
        $itens[$nome] = [IO.File]::ReadAllBytes($arquivo)
        if (!$itens[$nome].Length) { throw "Documento vazio em $nome." }
    }
    $mem = [IO.MemoryStream]::new()
    try {
        $arquivoZip = [IO.Compression.ZipArchive]::new($mem, [IO.Compression.ZipArchiveMode]::Create, $true)
        try {
            foreach ($nome in $itens.Keys) {
                $item = $arquivoZip.CreateEntry($nome)
                $item.LastWriteTime = [DateTimeOffset]::new(2000,1,1,0,0,0,[TimeSpan]::Zero)
                $fluxo = $item.Open()
                try { $fluxo.Write($itens[$nome], 0, $itens[$nome].Length) }
                finally { $fluxo.Dispose() }
            }
        } finally { $arquivoZip.Dispose() }
        return ,$mem.ToArray()
    } finally { $mem.Dispose() }
}

$raiz = Split-Path -Parent $PSScriptRoot
$original = Get-ArquivoLocal $Validado
$copia = Get-ArquivoLocal $Assinado
$destino = Get-ArquivoLocal $Zip
if ([IO.Path]::GetExtension($destino) -ine '.zip' -or [IO.Path]::GetExtension($copia) -ine '.exe') {
    throw 'Indique um EXE assinado e um destino ZIP.'
}
if ($Acao -eq 'Criar' -and (Test-Path -LiteralPath $destino)) { throw 'O ZIP ja existe.' }
$versaoCs = [IO.File]::ReadAllText((Get-ArquivoLocal (Join-Path $raiz 'Versao.cs')))
if ($versaoCs -cnotmatch 'AssemblyInformationalVersion\("([0-9]+\.[0-9]+\.[0-9]+-rc\.[0-9]+)"\)') {
    throw 'Versao candidata ausente em Versao.cs.'
}
$versao = $Matches[1]
$bytes = [IO.File]::ReadAllBytes($original)
if ((Get-Soma $bytes) -ne $SHA256Validado) { throw 'Hash do build validado divergente.' }
$leitura = [IO.File]::OpenRead($copia)
try {
    $exe = [IO.File]::ReadAllBytes($copia)
    Assert-MesmoBuild $bytes $exe
    $info = [Diagnostics.FileVersionInfo]::GetVersionInfo($copia)
    if ($info.ProductName -cne 'Traduz' -or $info.ProductVersion -cne $versao -or $info.OriginalFilename -ine 'Traduz.exe') {
        throw "Esperado Traduz.exe $versao."
    }
    Assert-Editor $copia
} finally { $leitura.Dispose() }

# Reconstituir o ZIP inteiro evita extrair ou interpretar entradas de um ZIP
# desconhecido. Duplicatas, scripts, metadados extras e bytes anexados falham.
$pacote = New-Pacote $exe
$soma = Get-Soma $pacote
if ($Acao -eq 'Criar') {
    $temporario = Join-Path ([IO.Path]::GetDirectoryName($destino)) ([IO.Path]::GetRandomFileName())
    $saida = [IO.File]::Open($temporario, [IO.FileMode]::CreateNew, [IO.FileAccess]::Write, [IO.FileShare]::None)
    try {
        try { $saida.Write($pacote, 0, $pacote.Length) } finally { $saida.Dispose() }
        if ((Get-FileHash -LiteralPath $temporario -Algorithm SHA256).Hash -ne $soma) { throw 'Erro de gravacao.' }
        [IO.File]::Move($temporario, $destino)
    } finally { [IO.File]::Delete($temporario) }
}
if ((Get-FileHash -LiteralPath $destino -Algorithm SHA256).Hash -ne $soma) {
    throw 'ZIP divergente do EXE autorizado, documentos ou formato de empacotamento.'
}
[pscustomobject]@{
    Versao = $versao
    SHA256Validado = $SHA256Validado
    SHA256Assinado = Get-Soma $exe
    CertificadoSHA256 = $CertificadoSHA256
    Zip = $destino
    SHA256Zip = $soma
}
