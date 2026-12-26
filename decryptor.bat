@echo off
title Aegis Encrypted Vault Decryptor (Zero-Dependency)
set "SELF=%~f0"
set "ARG1=%~1"
powershell -NoProfile -ExecutionPolicy Bypass -Command "$m='__PS_'+'START__'; $code=([IO.File]::ReadAllText($env:SELF) -split $m, 2)[1]; & ([scriptblock]::Create($code)) $env:ARG1"
echo.
pause
exit /b
__PS_START__
param([string]$InputPath)

[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Web.Extensions

if ([string]::IsNullOrWhiteSpace($InputPath) -or -not (Test-Path -LiteralPath $InputPath)) {
    $dlg = New-Object System.Windows.Forms.OpenFileDialog
    $dlg.Title = "Pilih file ekspor Aegis JSON terenkripsi"
    $dlg.Filter = "Aegis JSON (*.json)|*.json|All Files (*.*)|*.*"
    if ($dlg.ShowDialog() -ne [System.Windows.Forms.DialogResult]::OK) {
        Write-Host "Dibatalkan." -ForegroundColor Yellow
        return
    }
    $InputPath = $dlg.FileName
}

$csSource = @"
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;

public static class AegisNativeDecryptor
{
    [StructLayout(LayoutKind.Sequential)]
    private struct BCRYPT_AUTHENTICATED_CIPHER_MODE_INFO
    {
        public int cbSize;
        public int dwInfoVersion;
        public IntPtr pbNonce;
        public int cbNonce;
        public IntPtr pbAuthData;
        public int cbAuthData;
        public IntPtr pbTag;
        public int cbTag;
        public IntPtr pbMacContext;
        public int cbMacContext;
        public int cbAAD;
        public long cbData;
        public int dwFlags;

        public static BCRYPT_AUTHENTICATED_CIPHER_MODE_INFO Create()
        {
            var info = new BCRYPT_AUTHENTICATED_CIPHER_MODE_INFO();
            info.cbSize = Marshal.SizeOf(typeof(BCRYPT_AUTHENTICATED_CIPHER_MODE_INFO));
            info.dwInfoVersion = 1;
            return info;
        }
    }

    [DllImport("bcrypt.dll", CharSet = CharSet.Unicode)]
    private static extern uint BCryptOpenAlgorithmProvider(out IntPtr phAlgorithm, string pszAlgId, string pszImplementation, uint dwFlags);

    [DllImport("bcrypt.dll", CharSet = CharSet.Unicode)]
    private static extern uint BCryptSetProperty(IntPtr hObject, string pszProperty, byte[] pbInput, int cbInput, uint dwFlags);

    [DllImport("bcrypt.dll", CharSet = CharSet.Unicode)]
    private static extern uint BCryptGetProperty(IntPtr hObject, string pszProperty, byte[] pbOutput, int cbOutput, out int pcbResult, uint dwFlags);

    [DllImport("bcrypt.dll")]
    private static extern uint BCryptGenerateSymmetricKey(IntPtr hAlgorithm, out IntPtr phKey, byte[] pbKeyObject, int cbKeyObject, byte[] pbSecret, int cbSecret, uint dwFlags);

    [DllImport("bcrypt.dll")]
    private static extern uint BCryptDecrypt(IntPtr hKey, byte[] pbInput, int cbInput, ref BCRYPT_AUTHENTICATED_CIPHER_MODE_INFO pPaddingInfo, byte[] pbIV, int cbIV, byte[] pbOutput, int cbOutput, out int pcbResult, uint dwFlags);

    [DllImport("bcrypt.dll")]
    private static extern uint BCryptDestroyKey(IntPtr hKey);

    [DllImport("bcrypt.dll")]
    private static extern uint BCryptCloseAlgorithmProvider(IntPtr hAlgorithm, uint dwFlags);

    private static byte[] HexToBytes(string hex)
    {
        int len = hex.Length / 2;
        byte[] bytes = new byte[len];
        for (int i = 0; i < len; i++)
            bytes[i] = Convert.ToByte(hex.Substring(i * 2, 2), 16);
        return bytes;
    }

    private static byte[] Pbkdf2Sha256(byte[] password, byte[] salt, int iterations, int outputLen)
    {
        using (var hmac = new HMACSHA256(password))
        {
            int hashLen = 32;
            int blockCount = (outputLen + hashLen - 1) / hashLen;
            byte[] result = new byte[outputLen];
            byte[] saltBlock = new byte[salt.Length + 4];
            Buffer.BlockCopy(salt, 0, saltBlock, 0, salt.Length);

            for (int block = 1; block <= blockCount; block++)
            {
                saltBlock[salt.Length] = (byte)(block >> 24);
                saltBlock[salt.Length + 1] = (byte)(block >> 16);
                saltBlock[salt.Length + 2] = (byte)(block >> 8);
                saltBlock[salt.Length + 3] = (byte)block;

                byte[] u = hmac.ComputeHash(saltBlock);
                byte[] t = (byte[])u.Clone();

                for (int i = 1; i < iterations; i++)
                {
                    u = hmac.ComputeHash(u);
                    for (int j = 0; j < hashLen; j++) t[j] ^= u[j];
                }

                int offset = (block - 1) * hashLen;
                int copyLen = Math.Min(hashLen, outputLen - offset);
                Buffer.BlockCopy(t, 0, result, offset, copyLen);
            }
            return result;
        }
    }

    private static uint RotL(uint a, int b)
    {
        return (a << b) | (a >> (32 - b));
    }

    private static void Salsa20_8(uint[] B)
    {
        uint[] x = new uint[16];
        Array.Copy(B, x, 16);
        for (int i = 0; i < 4; i++)
        {
            x[4] ^= RotL(x[0] + x[12], 7); x[8] ^= RotL(x[4] + x[0], 9); x[12] ^= RotL(x[8] + x[4], 13); x[0] ^= RotL(x[12] + x[8], 18);
            x[9] ^= RotL(x[5] + x[1], 7); x[13] ^= RotL(x[9] + x[5], 9); x[1] ^= RotL(x[13] + x[9], 13); x[5] ^= RotL(x[1] + x[13], 18);
            x[14] ^= RotL(x[10] + x[6], 7); x[2] ^= RotL(x[14] + x[10], 9); x[6] ^= RotL(x[2] + x[14], 13); x[10] ^= RotL(x[6] + x[2], 18);
            x[3] ^= RotL(x[15] + x[11], 7); x[7] ^= RotL(x[3] + x[15], 9); x[11] ^= RotL(x[7] + x[3], 13); x[15] ^= RotL(x[11] + x[7], 18);

            x[1] ^= RotL(x[0] + x[3], 7); x[2] ^= RotL(x[1] + x[0], 9); x[3] ^= RotL(x[2] + x[1], 13); x[0] ^= RotL(x[3] + x[2], 18);
            x[6] ^= RotL(x[5] + x[4], 7); x[7] ^= RotL(x[6] + x[5], 9); x[4] ^= RotL(x[7] + x[6], 13); x[5] ^= RotL(x[4] + x[7], 18);
            x[11] ^= RotL(x[10] + x[9], 7); x[8] ^= RotL(x[11] + x[10], 9); x[9] ^= RotL(x[8] + x[11], 13); x[10] ^= RotL(x[9] + x[8], 18);
            x[12] ^= RotL(x[15] + x[14], 7); x[13] ^= RotL(x[12] + x[15], 9); x[14] ^= RotL(x[13] + x[12], 13); x[15] ^= RotL(x[14] + x[13], 18);
        }
        for (int i = 0; i < 16; i++) B[i] += x[i];
    }

    private static void BlockMix(uint[] B, int r)
    {
        uint[] X = new uint[16];
        Array.Copy(B, (2 * r - 1) * 16, X, 0, 16);
        uint[] Y = new uint[32 * r];

        for (int i = 0; i < 2 * r; i++)
        {
            int bOff = i * 16;
            for (int k = 0; k < 16; k++) X[k] ^= B[bOff + k];
            Salsa20_8(X);
            int yOff = ((i & 1) == 0 ? (i / 2) : (r + i / 2)) * 16;
            Array.Copy(X, 0, Y, yOff, 16);
        }
        Array.Copy(Y, 0, B, 0, Y.Length);
    }

    private static void ROMix(uint[] X, int r, int N)
    {
        uint[][] V = new uint[N][];
        for (int i = 0; i < N; i++)
        {
            V[i] = (uint[])X.Clone();
            BlockMix(X, r);
        }
        for (int i = 0; i < N; i++)
        {
            int j = (int)(X[(2 * r - 1) * 16] % (uint)N);
            uint[] vj = V[j];
            for (int k = 0; k < X.Length; k++) X[k] ^= vj[k];
            BlockMix(X, r);
        }
    }

    private static byte[] Scrypt(byte[] password, byte[] salt, int N, int r, int p, int dkLen)
    {
        int blockBytes = 128 * r;
        int blockWords = 32 * r;
        byte[] B = Pbkdf2Sha256(password, salt, 1, p * blockBytes);
        uint[] X = new uint[blockWords];

        for (int i = 0; i < p; i++)
        {
            int baseOff = i * blockBytes;
            for (int w = 0; w < blockWords; w++)
            {
                int o = baseOff + w * 4;
                X[w] = (uint)(B[o] | (B[o + 1] << 8) | (B[o + 2] << 16) | (B[o + 3] << 24));
            }
            ROMix(X, r, N);
            for (int w = 0; w < blockWords; w++)
            {
                int o = baseOff + w * 4;
                uint val = X[w];
                B[o] = (byte)val;
                B[o + 1] = (byte)(val >> 8);
                B[o + 2] = (byte)(val >> 16);
                B[o + 3] = (byte)(val >> 24);
            }
        }
        return Pbkdf2Sha256(password, B, 1, dkLen);
    }

    private static byte[] AesGcmDecrypt(byte[] key, byte[] nonce, byte[] tag, byte[] ciphertext)
    {
        IntPtr hAlg = IntPtr.Zero;
        IntPtr hKey = IntPtr.Zero;
        try
        {
            uint status = BCryptOpenAlgorithmProvider(out hAlg, "AES", null, 0);
            if (status != 0) throw new CryptographicException("BCryptOpenAlgorithmProvider error: 0x" + status.ToString("X"));

            byte[] modeBytes = Encoding.Unicode.GetBytes("ChainingModeGCM\0");
            status = BCryptSetProperty(hAlg, "ChainingMode", modeBytes, modeBytes.Length, 0);
            if (status != 0) throw new CryptographicException("BCryptSetProperty error: 0x" + status.ToString("X"));

            byte[] objLenBuf = new byte[4];
            int pcb;
            status = BCryptGetProperty(hAlg, "ObjectLength", objLenBuf, objLenBuf.Length, out pcb, 0);
            if (status != 0) throw new CryptographicException("BCryptGetProperty error: 0x" + status.ToString("X"));
            int objLen = BitConverter.ToInt32(objLenBuf, 0);

            byte[] keyObj = new byte[objLen];
            status = BCryptGenerateSymmetricKey(hAlg, out hKey, keyObj, keyObj.Length, key, key.Length, 0);
            if (status != 0) throw new CryptographicException("BCryptGenerateSymmetricKey error: 0x" + status.ToString("X"));

            GCHandle hNonce = GCHandle.Alloc(nonce, GCHandleType.Pinned);
            GCHandle hTag = GCHandle.Alloc(tag, GCHandleType.Pinned);
            try
            {
                var auth = BCRYPT_AUTHENTICATED_CIPHER_MODE_INFO.Create();
                auth.pbNonce = hNonce.AddrOfPinnedObject();
                auth.cbNonce = nonce.Length;
                auth.pbTag = hTag.AddrOfPinnedObject();
                auth.cbTag = tag.Length;

                byte[] plain = new byte[ciphertext.Length];
                int outLen;
                status = BCryptDecrypt(hKey, ciphertext, ciphertext.Length, ref auth, null, 0, plain, plain.Length, out outLen, 0);
                if (status != 0) throw new CryptographicException("Auth tag mismatch / password salah: 0x" + status.ToString("X"));

                if (outLen != plain.Length)
                {
                    byte[] res = new byte[outLen];
                    Buffer.BlockCopy(plain, 0, res, 0, outLen);
                    return res;
                }
                return plain;
            }
            finally
            {
                hNonce.Free();
                hTag.Free();
            }
        }
        finally
        {
            if (hKey != IntPtr.Zero) BCryptDestroyKey(hKey);
            if (hAlg != IntPtr.Zero) BCryptCloseAlgorithmProvider(hAlg, 0);
        }
    }

    public static string DecryptVaultJson(string rawJson, byte[] passwordBytes)
    {
        var js = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
        var root = js.DeserializeObject(rawJson) as Dictionary<string, object>;
        if (root == null) throw new Exception("Format JSON tidak valid.");

        if (root.ContainsKey("db") && root["db"] is Dictionary<string, object>)
        {
            return js.Serialize(root["db"]);
        }

        var header = root["header"] as Dictionary<string, object>;
        var slotsObj = header["slots"] as object[];
        if (slotsObj == null || slotsObj.Length == 0)
            throw new Exception("Brankas tidak memiliki password slot.");

        byte[] masterKey = null;
        foreach (object sObj in slotsObj)
        {
            var slot = sObj as Dictionary<string, object>;
            if (slot == null || Convert.ToInt32(slot["type"]) != 1) continue;

            byte[] salt = HexToBytes(slot["salt"].ToString());
            int n = Convert.ToInt32(slot["n"]);
            int r = Convert.ToInt32(slot["r"]);
            int p = Convert.ToInt32(slot["p"]);

            byte[] derived = Scrypt(passwordBytes, salt, n, r, p, 32);
            var kp = slot["key_params"] as Dictionary<string, object>;
            byte[] nonce = HexToBytes(kp["nonce"].ToString());
            byte[] tag = HexToBytes(kp["tag"].ToString());
            byte[] encKey = HexToBytes(slot["key"].ToString());

            try
            {
                masterKey = AesGcmDecrypt(derived, nonce, tag, encKey);
                break;
            }
            catch (CryptographicException)
            {
                continue;
            }
        }

        if (masterKey == null)
            throw new Exception("Password salah atau gagal mendekripsi master key.");

        byte[] cipherDb = Convert.FromBase64String(root["db"].ToString());
        var dbParams = header["params"] as Dictionary<string, object>;
        byte[] dbNonce = HexToBytes(dbParams["nonce"].ToString());
        byte[] dbTag = HexToBytes(dbParams["tag"].ToString());

        byte[] plainDb = AesGcmDecrypt(masterKey, dbNonce, dbTag, cipherDb);
        return Encoding.UTF8.GetString(plainDb);
    }
}
"@

Add-Type -TypeDefinition $csSource -ReferencedAssemblies System.Web.Extensions

$rawJson = [IO.File]::ReadAllText($InputPath, [Text.Encoding]::UTF8)
$sec = Read-Host "Password Aegis" -AsSecureString
$bstr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($sec)
try {
    $pw = [Runtime.InteropServices.Marshal]::PtrToStringAuto($bstr)
} finally {
    [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($bstr)
}
$pwBytes = [Text.Encoding]::UTF8.GetBytes($pw)
$pw = $null

try {
    Write-Host "`nMendekripsi brankas (Scrypt + AES-256-GCM)..." -ForegroundColor Cyan
    $dbJson = [AegisNativeDecryptor]::DecryptVaultJson($rawJson, $pwBytes)
} catch {
    Write-Host ("`n[ERROR] " + $_.Exception.Message) -ForegroundColor Red
    return
} finally {
    [Array]::Clear($pwBytes, 0, $pwBytes.Length)
}

$js = New-Object System.Web.Script.Serialization.JavaScriptSerializer
$js.MaxJsonLength = [int]::MaxValue
$db = $js.DeserializeObject($dbJson)

Write-Host "`n============================================================" -ForegroundColor DarkGray
Write-Host " HASIL DEKRIPSI OTPAUTH URI (Tidak disimpan ke disk)" -ForegroundColor Green
Write-Host "============================================================`n" -ForegroundColor DarkGray

foreach ($e in $db["entries"]) {
    $type = "totp"
    if ($e.ContainsKey("type") -and $null -ne $e["type"] -and -not [string]::IsNullOrWhiteSpace($e["type"].ToString())) {
        $type = $e["type"].ToString().Trim().ToLowerInvariant()
    }
    $name = if ($e.ContainsKey("name") -and $null -ne $e["name"]) { $e["name"].ToString().Trim() } else { "" }
    $issuer = if ($e.ContainsKey("issuer") -and $null -ne $e["issuer"]) { $e["issuer"].ToString().Trim() } else { "" }
    $info = $e["info"]
    $secret = if ($null -ne $info -and $info.ContainsKey("secret") -and $null -ne $info["secret"]) { $info["secret"].ToString().Trim() } else { "" }

    if ([string]::IsNullOrEmpty($secret)) {
        Write-Host ("[SKIP] {0} | {1} (secret kosong)" -f $issuer, $name) -ForegroundColor Yellow
        continue
    }
    if ($type -ne "totp" -and $type -ne "hotp") {
        Write-Host ("[SKIP] {0} | {1} (tipe '{2}' tidak kompatibel dengan otpauth:// standar)" -f $issuer, $name, $type) -ForegroundColor Yellow
        continue
    }

    if (-not [string]::IsNullOrEmpty($issuer) -and -not [string]::IsNullOrEmpty($name)) {
        $label = [Uri]::EscapeDataString($issuer) + ":" + [Uri]::EscapeDataString($name)
    } elseif (-not [string]::IsNullOrEmpty($name)) {
        $label = [Uri]::EscapeDataString($name)
    } elseif (-not [string]::IsNullOrEmpty($issuer)) {
        $label = [Uri]::EscapeDataString($issuer)
    } else {
        $label = "Account"
    }

    $algo = if ($info.ContainsKey("algo") -and $null -ne $info["algo"]) { $info["algo"].ToString().Trim().ToUpperInvariant() } else { "SHA1" }
    $digits = if ($info.ContainsKey("digits") -and $null -ne $info["digits"]) { $info["digits"] } else { 6 }

    $parts = New-Object System.Collections.Generic.List[string]
    $parts.Add("secret=" + [Uri]::EscapeDataString($secret))
    if (-not [string]::IsNullOrEmpty($issuer)) {
        $parts.Add("issuer=" + [Uri]::EscapeDataString($issuer))
    }
    $parts.Add("algorithm=" + [Uri]::EscapeDataString($algo))
    $parts.Add("digits=" + $digits)

    if ($type -eq "totp") {
        $period = if ($info.ContainsKey("period") -and $null -ne $info["period"]) { $info["period"] } else { 30 }
        $parts.Add("period=" + $period)
    } else {
        $counter = if ($info.ContainsKey("counter") -and $null -ne $info["counter"]) { $info["counter"] } else { 0 }
        $parts.Add("counter=" + $counter)
    }

    $uri = "otpauth://" + $type + "/" + $label + "?" + ($parts -join "&")
    Write-Host $uri -ForegroundColor Cyan
}

Write-Host "`n[PERINGATAN] Tutup jendela ini setelah selesai menyalin URI!" -ForegroundColor Yellow
