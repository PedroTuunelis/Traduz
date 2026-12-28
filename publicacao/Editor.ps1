#requires -Version 5.1
function Get-Soma([byte[]]$Dados) {
    $sha = [Security.Cryptography.SHA256]::Create()
    try { return [BitConverter]::ToString($sha.ComputeHash($Dados)).Replace('-','') }
    finally { $sha.Dispose() }
}

# Somente para a opcao explicita sem assinatura no PowerShell 7.
# Nunca tratar uma assinatura invalida como ausencia de assinatura.
function Assert-SemAssinatura([string]$Caminho) {
    $entrada = [IO.File]::OpenRead($Caminho)
    try {
        $pe = [Reflection.PortableExecutable.PEReader]::new($entrada)
        try {
            $tabela = $pe.PEHeaders.PEHeader.CertificateTableDirectory
            if (!$pe.HasMetadata -or $pe.PEHeaders.CoffHeader.Machine -ne 'Amd64' -or
                $tabela.Size -or $tabela.RelativeVirtualAddress) {
                throw 'Exigido Traduz .NET x64 sem assinatura incorporada. Use o fluxo assinado para arquivos com certificado.'
            }
        } finally { $pe.Dispose() }
    } finally { $entrada.Dispose() }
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
