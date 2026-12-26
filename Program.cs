using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("OTP Helper")]
[assembly: AssemblyProduct("OTP Helper")]
[assembly: AssemblyVersion("1.1.0.0")]
[assembly: AssemblyFileVersion("1.1.0.0")]

namespace OTPHelper
{
    // =======================================================================
    // UI Helpers (GDI32 Native Rounded Corners)
    // =======================================================================
    public static class UIUtils
    {
        [DllImport("gdi32.dll", EntryPoint = "CreateRoundRectRgn")]
        public static extern IntPtr CreateRoundRectRgn(
            int nLeftRect, int nTopRect, int nRightRect, int nBottomRect,
            int nWidthEllipse, int nHeightEllipse);

        public static void SetRounded(Control control, int radius)
        {
            if (control.Width > 0 && control.Height > 0)
            {
                IntPtr ptr = CreateRoundRectRgn(0, 0, control.Width + 1, control.Height + 1, radius, radius);
                control.Region = Region.FromHrgn(ptr);
            }
        }
    }

    public sealed class DarkColorTable : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground { get { return Color.FromArgb(24, 28, 42); } }
        public override Color MenuBorder { get { return Color.FromArgb(51, 65, 85); } }
        public override Color MenuItemBorder { get { return Color.FromArgb(37, 99, 235); } }
        public override Color MenuItemSelected { get { return Color.FromArgb(37, 99, 235); } }
        public override Color MenuItemSelectedGradientBegin { get { return Color.FromArgb(37, 99, 235); } }
        public override Color MenuItemSelectedGradientEnd { get { return Color.FromArgb(37, 99, 235); } }
        public override Color MenuItemPressedGradientBegin { get { return Color.FromArgb(29, 78, 216); } }
        public override Color MenuItemPressedGradientEnd { get { return Color.FromArgb(29, 78, 216); } }
        public override Color ImageMarginGradientBegin { get { return Color.FromArgb(24, 28, 42); } }
        public override Color ImageMarginGradientMiddle { get { return Color.FromArgb(24, 28, 42); } }
        public override Color ImageMarginGradientEnd { get { return Color.FromArgb(24, 28, 42); } }
        public override Color SeparatorDark { get { return Color.FromArgb(51, 65, 85); } }
        public override Color SeparatorLight { get { return Color.FromArgb(24, 28, 42); } }
    }

    public class DarkComboBox : ComboBox
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct COMBOBOXINFO
        {
            public int cbSize;
            public RECT rcItem;
            public RECT rcButton;
            public int stateButton;
            public IntPtr hwndCombo;
            public IntPtr hwndItem;
            public IntPtr hwndList;
        }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool GetComboBoxInfo(IntPtr hwndCombo, ref COMBOBOXINFO pcbi);

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        private static extern int SetWindowTheme(IntPtr hWnd, string pszSubAppName, string pszSubIdList);

        public DarkComboBox()
        {
            this.DropDownStyle = ComboBoxStyle.DropDownList;
            this.DrawMode = DrawMode.OwnerDrawFixed;
            this.FlatStyle = FlatStyle.Flat;
            this.BackColor = Color.FromArgb(28, 32, 48);
            this.ForeColor = Color.White;
            this.ItemHeight = 21;
            this.IntegralHeight = false;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try
            {
                SetWindowTheme(this.Handle, "DarkMode_CFD", null);
                var cbi = new COMBOBOXINFO();
                cbi.cbSize = Marshal.SizeOf(typeof(COMBOBOXINFO));
                if (GetComboBoxInfo(this.Handle, ref cbi) && cbi.hwndList != IntPtr.Zero)
                    SetWindowTheme(cbi.hwndList, "DarkMode_Explorer", null);
            }
            catch { }
        }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= this.Items.Count) return;

            bool isEdit = (e.State & DrawItemState.ComboBoxEdit) == DrawItemState.ComboBoxEdit;
            bool isSelected = !isEdit && ((e.State & DrawItemState.Selected) == DrawItemState.Selected);

            Color bg = isSelected ? Color.FromArgb(37, 99, 235) : Color.FromArgb(28, 32, 48);
            Color fg = this.Enabled ? Color.White : Color.FromArgb(100, 116, 139);

            using (var br = new SolidBrush(bg))
                e.Graphics.FillRectangle(br, e.Bounds);

            string text = GetItemText(this.Items[e.Index]);
            var textRect = new Rectangle(e.Bounds.X + 5, e.Bounds.Y, Math.Max(1, e.Bounds.Width - 7), e.Bounds.Height);
            TextFormatFlags flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
            TextRenderer.DrawText(e.Graphics, text, this.Font, textRect, fg, flags);
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            const int WM_PAINT = 0x000F;
            if (m.Msg != WM_PAINT || this.DropDownStyle == ComboBoxStyle.Simple || !this.IsHandleCreated)
                return;

            using (Graphics g = Graphics.FromHwnd(this.Handle))
            {
                int w = this.ClientSize.Width;
                int h = this.ClientSize.Height;
                if (w <= 2 || h <= 2) return;

                int btnW = SystemInformation.VerticalScrollBarWidth;
                Rectangle rectBtn = new Rectangle(Math.Max(1, w - btnW - 1), 1, btnW, Math.Max(1, h - 2));
                try
                {
                    var cbi = new COMBOBOXINFO();
                    cbi.cbSize = Marshal.SizeOf(typeof(COMBOBOXINFO));
                    if (GetComboBoxInfo(this.Handle, ref cbi) && cbi.rcButton.Right > cbi.rcButton.Left)
                    {
                        int bx = Math.Max(1, cbi.rcButton.Left);
                        int bw = Math.Max(btnW, w - bx - 1);
                        rectBtn = new Rectangle(bx, 1, bw, Math.Max(1, h - 2));
                    }
                }
                catch { }

                // Cover native Win32 light inner bevel around text box
                using (var innerPen = new Pen(Color.FromArgb(28, 32, 48), 2))
                    g.DrawRectangle(innerPen, 1, 1, Math.Max(1, w - 3), Math.Max(1, h - 3));

                Color btnFill = this.Enabled ? Color.FromArgb(38, 43, 63) : Color.FromArgb(26, 30, 44);
                using (var brBtn = new SolidBrush(btnFill))
                    g.FillRectangle(brBtn, rectBtn);

                using (var divPen = new Pen(Color.FromArgb(51, 65, 85), 1))
                    g.DrawLine(divPen, rectBtn.Left, 1, rectBtn.Left, h - 2);

                int cx = rectBtn.X + rectBtn.Width / 2;
                int cy = rectBtn.Y + rectBtn.Height / 2;
                Color arrowCol = this.Enabled ? Color.FromArgb(203, 213, 225) : Color.FromArgb(100, 116, 139);
                var prevSmooth = g.SmoothingMode;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var arrowPen = new Pen(arrowCol, 1.6f))
                {
                    g.DrawLines(arrowPen, new Point[]
                    {
                        new Point(cx - 4, cy - 2),
                        new Point(cx, cy + 2),
                        new Point(cx + 4, cy - 2)
                    });
                }
                g.SmoothingMode = prevSmooth;

                Color borderCol = (this.Focused || this.DroppedDown)
                    ? Color.FromArgb(59, 130, 246)
                    : Color.FromArgb(51, 65, 85);
                using (var outerPen = new Pen(borderCol, 1))
                    g.DrawRectangle(outerPen, 0, 0, w - 1, h - 1);
            }
        }
    }

    public class DoubleBufferedPanel : Panel
    {
        public DoubleBufferedPanel()
        {
            this.DoubleBuffered = true;
            this.ResizeRedraw = true;
        }
    }

    public class ClickableLabel : Label
    {
        public ClickableLabel()
        {
            this.SetStyle(ControlStyles.StandardDoubleClick, false);
        }
    }

    /// <summary>
    /// Vertical scroll container with slim dark-mode pill scrollbar and zero horizontal overflow.
    /// </summary>
    public class DarkScrollPanel : DoubleBufferedPanel
    {
        private readonly DoubleBufferedPanel content;
        private readonly DoubleBufferedPanel track;
        private int scrollY;
        private int contentHeight;
        private bool dragging;
        private int dragStartMouseY;
        private int dragStartScrollY;
        private bool hoveringThumb;

        public Panel ContentPanel { get { return content; } }
        public int ViewportWidth { get { return Math.Max(0, this.ClientSize.Width - track.Width); } }

        public DarkScrollPanel()
        {
            this.BackColor = Color.FromArgb(15, 17, 26);

            content = new DoubleBufferedPanel
            {
                Location = new Point(0, 0),
                BackColor = Color.FromArgb(15, 17, 26)
            };

            track = new DoubleBufferedPanel
            {
                Dock = DockStyle.Right,
                Width = 10,
                BackColor = Color.FromArgb(15, 17, 26),
                Cursor = Cursors.Hand
            };

            track.Paint += OnTrackPaint;
            track.MouseDown += OnTrackMouseDown;
            track.MouseMove += OnTrackMouseMove;
            track.MouseUp += (s, e) => { dragging = false; };
            track.MouseEnter += (s, e) => { hoveringThumb = true; track.Invalidate(); };
            track.MouseLeave += (s, e) => { hoveringThumb = false; track.Invalidate(); };

            this.Controls.Add(content);
            this.Controls.Add(track);

            this.Resize += (s, e) => SyncLayout();
        }

        public void SetContentHeight(int height)
        {
            contentHeight = Math.Max(0, height);
            SyncLayout();
        }

        public void ScrollBy(int deltaPixels)
        {
            int maxScroll = Math.Max(0, contentHeight - this.ClientSize.Height);
            int next = Math.Max(0, Math.Min(maxScroll, scrollY + deltaPixels));
            if (next != scrollY)
            {
                scrollY = next;
                content.Top = -scrollY;
                track.Invalidate();
            }
        }

        private void SyncLayout()
        {
            int vw = ViewportWidth;
            int vh = Math.Max(0, this.ClientSize.Height);
            int maxScroll = Math.Max(0, contentHeight - vh);
            if (scrollY > maxScroll) scrollY = maxScroll;
            content.Bounds = new Rectangle(0, -scrollY, vw, Math.Max(vh, contentHeight));
            track.Invalidate();
        }

        private Rectangle GetThumbRect()
        {
            int vh = this.ClientSize.Height;
            if (contentHeight <= vh || vh <= 0) return Rectangle.Empty;

            int trackPad = 4;
            int trackH = Math.Max(1, vh - trackPad * 2);
            int thumbH = Math.Max(28, (int)((double)vh / contentHeight * trackH));
            int maxScroll = contentHeight - vh;
            int maxThumbY = Math.Max(0, trackH - thumbH);
            int thumbY = trackPad + (maxScroll > 0 ? (int)((double)scrollY / maxScroll * maxThumbY) : 0);
            return new Rectangle(2, thumbY, 6, thumbH);
        }

        private void OnTrackPaint(object sender, PaintEventArgs e)
        {
            Rectangle thumb = GetThumbRect();
            if (thumb.IsEmpty) return;

            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Color c = (dragging || hoveringThumb) ? Color.FromArgb(90, 102, 132) : Color.FromArgb(52, 60, 82);
            using (var brush = new SolidBrush(c))
            using (var path = new GraphicsPath())
            {
                int r = 6;
                path.AddArc(thumb.X, thumb.Y, r, r, 180, 90);
                path.AddArc(thumb.Right - r, thumb.Y, r, r, 270, 90);
                path.AddArc(thumb.Right - r, thumb.Bottom - r, r, r, 0, 90);
                path.AddArc(thumb.X, thumb.Bottom - r, r, r, 90, 90);
                path.CloseFigure();
                e.Graphics.FillPath(brush, path);
            }
        }

        private void OnTrackMouseDown(object sender, MouseEventArgs e)
        {
            Rectangle thumb = GetThumbRect();
            if (thumb.IsEmpty) return;

            if (thumb.Contains(e.Location))
            {
                dragging = true;
                dragStartMouseY = e.Y;
                dragStartScrollY = scrollY;
            }
            else
            {
                int vh = this.ClientSize.Height;
                int trackH = Math.Max(1, vh - 8);
                int maxScroll = Math.Max(0, contentHeight - vh);
                int maxThumbY = Math.Max(1, trackH - thumb.Height);
                double ratio = Math.Max(0.0, Math.Min(1.0, (double)(e.Y - 4 - thumb.Height / 2) / maxThumbY));
                scrollY = (int)(ratio * maxScroll);
                content.Top = -scrollY;
                track.Invalidate();
            }
        }

        private void OnTrackMouseMove(object sender, MouseEventArgs e)
        {
            if (!dragging) return;
            int vh = this.ClientSize.Height;
            Rectangle thumb = GetThumbRect();
            if (thumb.IsEmpty) return;

            int trackH = Math.Max(1, vh - 8);
            int maxThumbY = Math.Max(1, trackH - thumb.Height);
            int maxScroll = Math.Max(0, contentHeight - vh);
            int dy = e.Y - dragStartMouseY;
            int next = dragStartScrollY + (int)((double)dy / maxThumbY * maxScroll);
            scrollY = Math.Max(0, Math.Min(maxScroll, next));
            content.Top = -scrollY;
            track.Invalidate();
        }
    }

    // =======================================================================
    // Data Models
    // =======================================================================
    public class OtpItem
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Issuer { get; set; }
        public string EncryptedSecret { get; set; }
        public string Iv { get; set; }
        public int Digits { get; set; }
        public int Period { get; set; }
        public string Algorithm { get; set; }

        public OtpItem()
        {
            Digits = 6;
            Period = 30;
            Algorithm = "sha1";
        }
    }

    public class VaultData
    {
        public string MasterHash { get; set; }
        public string Salt { get; set; }
        public bool AutoLock5Min { get; set; }
        public List<OtpItem> Items { get; set; }

        public VaultData()
        {
            AutoLock5Min = true;
            Items = new List<OtpItem>();
        }
    }

    // =======================================================================
    // Cryptography (PBKDF2-HMAC-SHA256 100k + AES-256-CBC)
    // =======================================================================
    public static class Crypto
    {
        public static string HashPassword(string password, byte[] salt)
        {
            using (var pbkdf2 = new Rfc2898DeriveBytes(password, salt, 100000))
            {
                byte[] hash = pbkdf2.GetBytes(32);
                return Convert.ToBase64String(hash);
            }
        }

        public static bool VerifyPassword(string password, byte[] salt, string expectedHashBase64)
        {
            string hash = HashPassword(password, salt);
            return hash == expectedHashBase64;
        }

        public static byte[] DeriveKey(string password, byte[] salt)
        {
            using (var kdf = new Rfc2898DeriveBytes(password, salt, 100000))
            {
                return kdf.GetBytes(32);
            }
        }

        public static void EncryptWithKey(string plainText, byte[] key, out string cipherBase64, out string ivBase64)
        {
            using (var aes = Aes.Create())
            {
                aes.KeySize = 256;
                aes.Key = key;
                aes.GenerateIV();
                ivBase64 = Convert.ToBase64String(aes.IV);

                using (var ms = new MemoryStream())
                {
                    using (var cs = new CryptoStream(ms, aes.CreateEncryptor(), CryptoStreamMode.Write))
                    {
                        byte[] plainBytes = Encoding.UTF8.GetBytes(plainText);
                        cs.Write(plainBytes, 0, plainBytes.Length);
                        cs.FlushFinalBlock();
                    }
                    cipherBase64 = Convert.ToBase64String(ms.ToArray());
                }
            }
        }

        public static string DecryptWithKey(string cipherBase64, string ivBase64, byte[] key)
        {
            byte[] iv = Convert.FromBase64String(ivBase64);
            byte[] cipherBytes = Convert.FromBase64String(cipherBase64);

            using (var aes = Aes.Create())
            {
                aes.KeySize = 256;
                aes.Key = key;
                aes.IV = iv;

                using (var ms = new MemoryStream())
                {
                    using (var cs = new CryptoStream(ms, aes.CreateDecryptor(), CryptoStreamMode.Write))
                    {
                        cs.Write(cipherBytes, 0, cipherBytes.Length);
                        cs.FlushFinalBlock();
                    }
                    return Encoding.UTF8.GetString(ms.ToArray());
                }
            }
        }

        public static void Encrypt(string plainText, string password, byte[] salt, out string cipherBase64, out string ivBase64)
        {
            byte[] key = DeriveKey(password, salt);
            try { EncryptWithKey(plainText, key, out cipherBase64, out ivBase64); }
            finally { Array.Clear(key, 0, key.Length); }
        }

        public static string Decrypt(string cipherBase64, string ivBase64, string password, byte[] salt)
        {
            byte[] key = DeriveKey(password, salt);
            try { return DecryptWithKey(cipherBase64, ivBase64, key); }
            finally { Array.Clear(key, 0, key.Length); }
        }
    }

    // =======================================================================
    // RFC 6238 TOTP Engine & Base32 Decoder
    // =======================================================================
    public static class Totp
    {
        public static string CleanSecret(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                throw new ArgumentException("Secret key tidak boleh kosong.");

            string cleaned = raw.Trim().Replace(" ", "").Replace("-", "").ToUpperInvariant();
            int pad = (8 - (cleaned.Length % 8)) % 8;
            cleaned += new string('=', pad);

            foreach (char c in cleaned)
            {
                if (!((c >= 'A' && c <= 'Z') || (c >= '2' && c <= '7') || c == '='))
                    throw new ArgumentException("Secret mengandung karakter ilegal. Base32 hanya mengizinkan A-Z dan 2-7.");
            }
            return cleaned;
        }

        public static byte[] Base32Decode(string input)
        {
            string clean = CleanSecret(input).TrimEnd('=');
            List<byte> bytes = new List<byte>();
            int buffer = 0;
            int bitsLeft = 0;

            foreach (char c in clean)
            {
                int val;
                if (c >= 'A' && c <= 'Z') val = c - 'A';
                else if (c >= '2' && c <= '7') val = c - '2' + 26;
                else throw new ArgumentException("Karakter tidak valid.");

                buffer = (buffer << 5) | val;
                bitsLeft += 5;
                if (bitsLeft >= 8)
                {
                    bytes.Add((byte)(buffer >> (bitsLeft - 8)));
                    bitsLeft -= 8;
                }
            }
            return bytes.ToArray();
        }

        public static string Base32Encode(byte[] data)
        {
            if (data == null || data.Length == 0) return "";
            const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
            var sb = new StringBuilder((data.Length * 8 + 4) / 5);
            int buffer = 0;
            int bitsLeft = 0;
            for (int i = 0; i < data.Length; i++)
            {
                buffer = (buffer << 8) | data[i];
                bitsLeft += 8;
                while (bitsLeft >= 5)
                {
                    bitsLeft -= 5;
                    sb.Append(alphabet[(buffer >> bitsLeft) & 31]);
                }
            }
            if (bitsLeft > 0)
                sb.Append(alphabet[(buffer << (5 - bitsLeft)) & 31]);
            while (sb.Length % 8 != 0) sb.Append('=');
            return sb.ToString();
        }

        public static string Generate(string base32Secret, int digits = 6, int period = 30, string algorithm = "sha1")
        {
            try
            {
                byte[] key = Base32Decode(base32Secret);
                long epoch = (long)(DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;
                long counter = epoch / period;

                byte[] counterBytes = BitConverter.GetBytes(counter);
                if (BitConverter.IsLittleEndian) Array.Reverse(counterBytes);

                HMAC hmac;
                string alg = algorithm.ToLowerInvariant();
                if (alg == "sha256") hmac = new HMACSHA256(key);
                else if (alg == "sha512") hmac = new HMACSHA512(key);
                else hmac = new HMACSHA1(key);

                using (hmac)
                {
                    byte[] hash = hmac.ComputeHash(counterBytes);
                    int offset = hash[hash.Length - 1] & 0x0F;
                    int binary = ((hash[offset] & 0x7F) << 24)
                               | ((hash[offset + 1] & 0xFF) << 16)
                               | ((hash[offset + 2] & 0xFF) << 8)
                               | (hash[offset + 3] & 0xFF);

                    int otp = binary % (int)Math.Pow(10, digits);
                    return otp.ToString(new string('0', digits));
                }
            }
            catch
            {
                return "ERROR";
            }
        }
    }

    // =======================================================================
    // ISO/IEC 18004 QR Code Encoder (Zero-Dependency, Nayuki Algorithm)
    // =======================================================================
    public sealed class CrispPictureBox : PictureBox
    {
        protected override void OnPaint(PaintEventArgs pe)
        {
            pe.Graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
            pe.Graphics.PixelOffsetMode = PixelOffsetMode.Half;
            base.OnPaint(pe);
        }
    }

    public static class QrEncoder
    {
        public enum Ecc { Low = 0, Medium = 1, Quartile = 2, High = 3 }

        private static readonly int[] EccFormatBits = { 1, 0, 3, 2 };

        private static readonly int[][] EccCodewordsPerBlock =
        {
            new[] {-1,  7, 10, 15, 20, 26, 18, 20, 24, 30, 18, 20, 24, 26, 30, 22, 24, 28, 30, 28, 28, 28, 28, 30, 30, 26, 28, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30},
            new[] {-1, 10, 16, 26, 18, 24, 16, 18, 22, 22, 26, 30, 22, 22, 24, 24, 28, 28, 26, 26, 26, 26, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28},
            new[] {-1, 13, 22, 18, 26, 18, 24, 18, 22, 20, 24, 28, 26, 24, 20, 30, 24, 28, 28, 26, 30, 28, 30, 30, 30, 30, 28, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30},
            new[] {-1, 17, 28, 22, 16, 22, 28, 26, 26, 24, 28, 24, 28, 22, 24, 24, 30, 28, 28, 26, 28, 30, 24, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30}
        };

        private static readonly int[][] NumErrorCorrectionBlocks =
        {
            new[] {-1, 1, 1, 1, 1, 1, 2, 2, 2, 2, 4, 4, 4, 4, 4, 6, 6, 6, 6, 7, 8, 8, 9, 9, 10, 12, 12, 12, 13, 14, 15, 16, 17, 18, 19, 19, 20, 21, 22, 24, 25},
            new[] {-1, 1, 1, 1, 2, 2, 4, 4, 4, 5, 5, 5, 8, 9, 9, 10, 10, 11, 13, 14, 16, 17, 17, 18, 20, 21, 23, 25, 26, 28, 29, 31, 33, 35, 37, 38, 40, 43, 45, 47, 49},
            new[] {-1, 1, 1, 2, 2, 4, 4, 6, 6, 8, 8, 8, 10, 12, 16, 12, 17, 16, 18, 21, 20, 23, 23, 25, 27, 29, 34, 34, 35, 38, 40, 43, 45, 48, 51, 53, 56, 59, 62, 65, 68},
            new[] {-1, 1, 1, 2, 4, 4, 4, 5, 6, 8, 8, 11, 11, 16, 16, 18, 16, 19, 21, 25, 25, 25, 34, 30, 32, 35, 37, 40, 42, 45, 48, 51, 54, 57, 60, 63, 66, 70, 74, 77, 81}
        };

        private sealed class BitBuffer
        {
            private readonly List<byte> data = new List<byte>();
            private int bitLength;

            public int BitLength { get { return bitLength; } }

            public void AppendBits(uint val, int len)
            {
                for (int i = len - 1; i >= 0; i--)
                {
                    if ((bitLength & 7) == 0) data.Add(0);
                    if (((val >> i) & 1U) != 0)
                        data[bitLength >> 3] |= (byte)(1 << (7 - (bitLength & 7)));
                    bitLength++;
                }
            }

            public byte[] ToBytes() { return data.ToArray(); }
        }

        public sealed class QrMatrix
        {
            public readonly int Size;
            private readonly bool[,] modules;
            private readonly bool[,] isFunction;

            public QrMatrix(int version, Ecc ecl, byte[] rawCodewords)
            {
                Size = version * 4 + 17;
                modules = new bool[Size, Size];
                isFunction = new bool[Size, Size];

                DrawFunctionPatterns(version, ecl);
                DrawCodewords(rawCodewords);

                int minPenalty = int.MaxValue;
                int bestMask = 0;
                for (int i = 0; i < 8; i++)
                {
                    ApplyMask(i);
                    DrawFormatBits(ecl, i);
                    int penalty = GetPenaltyScore();
                    if (penalty < minPenalty)
                    {
                        bestMask = i;
                        minPenalty = penalty;
                    }
                    ApplyMask(i);
                }
                ApplyMask(bestMask);
                DrawFormatBits(ecl, bestMask);
            }

            public bool GetModule(int x, int y)
            {
                return 0 <= x && x < Size && 0 <= y && y < Size && modules[y, x];
            }

            private void SetFunctionModule(int x, int y, bool isDark)
            {
                modules[y, x] = isDark;
                isFunction[y, x] = true;
            }

            private void DrawFunctionPatterns(int version, Ecc ecl)
            {
                for (int i = 0; i < Size; i++)
                {
                    SetFunctionModule(6, i, i % 2 == 0);
                    SetFunctionModule(i, 6, i % 2 == 0);
                }

                DrawFinderPattern(3, 3);
                DrawFinderPattern(Size - 4, 3);
                DrawFinderPattern(3, Size - 4);

                int[] alignPos = GetAlignmentPatternPositions(version, Size);
                int numAlign = alignPos.Length;
                for (int i = 0; i < numAlign; i++)
                {
                    for (int j = 0; j < numAlign; j++)
                    {
                        if (!((i == 0 && j == 0) || (i == 0 && j == numAlign - 1) || (i == numAlign - 1 && j == 0)))
                            DrawAlignmentPattern(alignPos[i], alignPos[j]);
                    }
                }

                DrawFormatBits(ecl, 0);
                DrawVersion(version);
            }

            private void DrawFinderPattern(int x, int y)
            {
                for (int dy = -4; dy <= 4; dy++)
                {
                    for (int dx = -4; dx <= 4; dx++)
                    {
                        int xx = x + dx;
                        int yy = y + dy;
                        if (0 <= xx && xx < Size && 0 <= yy && yy < Size)
                        {
                            int dist = Math.Max(Math.Abs(dx), Math.Abs(dy));
                            SetFunctionModule(xx, yy, dist != 2 && dist != 4);
                        }
                    }
                }
            }

            private void DrawAlignmentPattern(int x, int y)
            {
                for (int dy = -2; dy <= 2; dy++)
                {
                    for (int dx = -2; dx <= 2; dx++)
                        SetFunctionModule(x + dx, y + dy, Math.Max(Math.Abs(dx), Math.Abs(dy)) != 1);
                }
            }

            private void DrawFormatBits(Ecc ecl, int mask)
            {
                int data = (EccFormatBits[(int)ecl] << 3) | mask;
                int rem = data;
                for (int i = 0; i < 10; i++)
                    rem = (rem << 1) ^ (((rem >> 9) & 1) * 0x537);
                int bits = ((data << 10) | rem) ^ 0x5412;

                for (int i = 0; i <= 5; i++) SetFunctionModule(8, i, ((bits >> i) & 1) != 0);
                SetFunctionModule(8, 7, ((bits >> 6) & 1) != 0);
                SetFunctionModule(8, 8, ((bits >> 7) & 1) != 0);
                SetFunctionModule(7, 8, ((bits >> 8) & 1) != 0);
                for (int i = 9; i < 15; i++) SetFunctionModule(14 - i, 8, ((bits >> i) & 1) != 0);

                for (int i = 0; i < 8; i++) SetFunctionModule(Size - 1 - i, 8, ((bits >> i) & 1) != 0);
                for (int i = 8; i < 15; i++) SetFunctionModule(8, Size - 15 + i, ((bits >> i) & 1) != 0);
                SetFunctionModule(8, Size - 8, true);
            }

            private void DrawVersion(int version)
            {
                if (version < 7) return;
                int rem = version;
                for (int i = 0; i < 12; i++)
                    rem = (rem << 1) ^ (((rem >> 11) & 1) * 0x1F25);
                int bits = (version << 12) | rem;

                for (int i = 0; i < 18; i++)
                {
                    bool bit = ((bits >> i) & 1) != 0;
                    int a = Size - 11 + i % 3;
                    int b = i / 3;
                    SetFunctionModule(a, b, bit);
                    SetFunctionModule(b, a, bit);
                }
            }

            private void DrawCodewords(byte[] data)
            {
                int i = 0;
                for (int right = Size - 1; right >= 1; right -= 2)
                {
                    if (right == 6) right = 5;
                    for (int vert = 0; vert < Size; vert++)
                    {
                        for (int j = 0; j < 2; j++)
                        {
                            int x = right - j;
                            bool upward = ((right + 1) & 2) == 0;
                            int y = upward ? Size - 1 - vert : vert;
                            if (!isFunction[y, x] && i < data.Length * 8)
                            {
                                modules[y, x] = ((data[i >> 3] >> (7 - (i & 7))) & 1) != 0;
                                i++;
                            }
                        }
                    }
                }
            }

            private void ApplyMask(int mask)
            {
                for (int y = 0; y < Size; y++)
                {
                    for (int x = 0; x < Size; x++)
                    {
                        if (isFunction[y, x]) continue;
                        bool invert = false;
                        switch (mask)
                        {
                            case 0: invert = (x + y) % 2 == 0; break;
                            case 1: invert = y % 2 == 0; break;
                            case 2: invert = x % 3 == 0; break;
                            case 3: invert = (x + y) % 3 == 0; break;
                            case 4: invert = (x / 3 + y / 2) % 2 == 0; break;
                            case 5: invert = x * y % 2 + x * y % 3 == 0; break;
                            case 6: invert = (x * y % 2 + x * y % 3) % 2 == 0; break;
                            case 7: invert = ((x + y) % 2 + x * y % 3) % 2 == 0; break;
                        }
                        modules[y, x] ^= invert;
                    }
                }
            }

            private int GetPenaltyScore()
            {
                int result = 0;
                for (int y = 0; y < Size; y++)
                {
                    bool runColor = false;
                    int runX = 0;
                    int[] runHistory = new int[7];
                    for (int x = 0; x < Size; x++)
                    {
                        if (modules[y, x] == runColor)
                        {
                            runX++;
                            if (runX == 5) result += 3;
                            else if (runX > 5) result++;
                        }
                        else
                        {
                            FinderPenaltyAddHistory(runX, runHistory, Size);
                            if (!runColor) result += FinderPenaltyCountPatterns(runHistory) * 40;
                            runColor = modules[y, x];
                            runX = 1;
                        }
                    }
                    result += FinderPenaltyTerminateAndCount(runColor, runX, runHistory, Size) * 40;
                }

                for (int x = 0; x < Size; x++)
                {
                    bool runColor = false;
                    int runY = 0;
                    int[] runHistory = new int[7];
                    for (int y = 0; y < Size; y++)
                    {
                        if (modules[y, x] == runColor)
                        {
                            runY++;
                            if (runY == 5) result += 3;
                            else if (runY > 5) result++;
                        }
                        else
                        {
                            FinderPenaltyAddHistory(runY, runHistory, Size);
                            if (!runColor) result += FinderPenaltyCountPatterns(runHistory) * 40;
                            runColor = modules[y, x];
                            runY = 1;
                        }
                    }
                    result += FinderPenaltyTerminateAndCount(runColor, runY, runHistory, Size) * 40;
                }

                for (int y = 0; y < Size - 1; y++)
                {
                    for (int x = 0; x < Size - 1; x++)
                    {
                        bool c = modules[y, x];
                        if (c == modules[y, x + 1] && c == modules[y + 1, x] && c == modules[y + 1, x + 1])
                            result += 3;
                    }
                }

                int dark = 0;
                for (int y = 0; y < Size; y++)
                    for (int x = 0; x < Size; x++)
                        if (modules[y, x]) dark++;

                int total = Size * Size;
                result += (Math.Abs(dark * 20 - total * 10) / total) * 10;
                return result;
            }

            private static void FinderPenaltyAddHistory(int currentRunLength, int[] runHistory, int size)
            {
                if (runHistory[0] == 0)
                    currentRunLength += size;
                Array.Copy(runHistory, 0, runHistory, 1, runHistory.Length - 1);
                runHistory[0] = currentRunLength;
            }

            private static int FinderPenaltyCountPatterns(int[] runHistory)
            {
                int n = runHistory[1];
                bool core = n > 0 && runHistory[2] == n && runHistory[3] == n * 3 && runHistory[4] == n && runHistory[5] == n;
                return (core && runHistory[0] >= n * 4 && runHistory[6] >= n ? 1 : 0)
                     + (core && runHistory[6] >= n * 4 && runHistory[0] >= n ? 1 : 0);
            }

            private static int FinderPenaltyTerminateAndCount(bool currentRunColor, int currentRunLength, int[] runHistory, int size)
            {
                if (currentRunColor)
                {
                    FinderPenaltyAddHistory(currentRunLength, runHistory, size);
                    currentRunLength = 0;
                }
                currentRunLength += size;
                FinderPenaltyAddHistory(currentRunLength, runHistory, size);
                return FinderPenaltyCountPatterns(runHistory);
            }
        }

        private static int GetNumRawDataModules(int ver)
        {
            int result = (16 * ver + 128) * ver + 64;
            if (ver >= 2)
            {
                int numAlign = ver / 7 + 2;
                result -= (25 * numAlign - 10) * numAlign - 55;
                if (ver >= 7) result -= 36;
            }
            return result;
        }

        private static int GetNumDataCodewords(int ver, Ecc ecl)
        {
            return GetNumRawDataModules(ver) / 8
                 - EccCodewordsPerBlock[(int)ecl][ver] * NumErrorCorrectionBlocks[(int)ecl][ver];
        }

        private static int[] GetAlignmentPatternPositions(int ver, int size)
        {
            if (ver == 1) return new int[0];
            int numAlign = ver / 7 + 2;
            int step = (ver * 8 + numAlign * 3 + 5) / (numAlign * 4 - 4) * 2;
            int[] result = new int[numAlign];
            result[0] = 6;
            for (int i = numAlign - 1, pos = size - 7; i >= 1; i--, pos -= step)
                result[i] = pos;
            return result;
        }

        private static int ReedSolomonMultiply(int x, int y)
        {
            int z = 0;
            for (int i = 7; i >= 0; i--)
            {
                z = (z << 1) ^ ((z >> 7) * 0x11D);
                z ^= ((y >> i) & 1) * x;
            }
            return z;
        }

        private static byte[] ReedSolomonComputeDivisor(int degree)
        {
            byte[] result = new byte[degree];
            result[degree - 1] = 1;
            int root = 1;
            for (int i = 0; i < degree; i++)
            {
                for (int j = 0; j < result.Length; j++)
                {
                    result[j] = (byte)ReedSolomonMultiply(result[j] & 0xFF, root);
                    if (j + 1 < result.Length) result[j] ^= result[j + 1];
                }
                root = ReedSolomonMultiply(root, 0x02);
            }
            return result;
        }

        private static byte[] ReedSolomonComputeRemainder(byte[] data, byte[] divisor)
        {
            byte[] result = new byte[divisor.Length];
            for (int i = 0; i < data.Length; i++)
            {
                int factor = (data[i] ^ result[0]) & 0xFF;
                Array.Copy(result, 1, result, 0, result.Length - 1);
                result[result.Length - 1] = 0;
                for (int j = 0; j < result.Length; j++)
                    result[j] ^= (byte)ReedSolomonMultiply(divisor[j] & 0xFF, factor);
            }
            return result;
        }

        private static byte[] AddEccAndInterleave(byte[] data, int ver, Ecc ecl)
        {
            int numBlocks = NumErrorCorrectionBlocks[(int)ecl][ver];
            int blockEccLen = EccCodewordsPerBlock[(int)ecl][ver];
            int rawCodewords = GetNumRawDataModules(ver) / 8;
            int numShortBlocks = numBlocks - rawCodewords % numBlocks;
            int shortBlockLen = rawCodewords / numBlocks;

            byte[][] dataBlocks = new byte[numBlocks][];
            byte[][] eccBlocks = new byte[numBlocks][];
            byte[] rsDiv = ReedSolomonComputeDivisor(blockEccLen);

            int k = 0;
            for (int i = 0; i < numBlocks; i++)
            {
                int datLen = shortBlockLen - blockEccLen + (i < numShortBlocks ? 0 : 1);
                byte[] dat = new byte[datLen];
                Array.Copy(data, k, dat, 0, datLen);
                k += datLen;
                dataBlocks[i] = dat;
                eccBlocks[i] = ReedSolomonComputeRemainder(dat, rsDiv);
            }

            byte[] result = new byte[rawCodewords];
            int idx = 0;
            int maxDataLen = shortBlockLen - blockEccLen + (numShortBlocks < numBlocks ? 1 : 0);
            for (int i = 0; i < maxDataLen; i++)
            {
                for (int j = 0; j < numBlocks; j++)
                {
                    if (i < dataBlocks[j].Length) result[idx++] = dataBlocks[j][i];
                }
            }
            for (int i = 0; i < blockEccLen; i++)
            {
                for (int j = 0; j < numBlocks; j++)
                    result[idx++] = eccBlocks[j][i];
            }
            return result;
        }

        public static QrMatrix EncodeText(string text, Ecc ecl)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(text ?? "");
            int version = -1;
            for (int v = 1; v <= 40; v++)
            {
                int usedBits = 4 + (v <= 9 ? 8 : 16) + bytes.Length * 8;
                if (usedBits <= GetNumDataCodewords(v, ecl) * 8)
                {
                    version = v;
                    break;
                }
            }
            if (version == -1)
                throw new ArgumentException("Data terlalu panjang untuk QR Code.");

            var bb = new BitBuffer();
            bb.AppendBits(0x4, 4);
            bb.AppendBits((uint)bytes.Length, version <= 9 ? 8 : 16);
            for (int i = 0; i < bytes.Length; i++) bb.AppendBits(bytes[i], 8);

            int dataCapBits = GetNumDataCodewords(version, ecl) * 8;
            bb.AppendBits(0, Math.Min(4, dataCapBits - bb.BitLength));
            int padBits = (8 - (bb.BitLength & 7)) & 7;
            bb.AppendBits(0, padBits);
            for (int pad = 0xEC; bb.BitLength < dataCapBits; pad ^= 0xEC ^ 0x11)
                bb.AppendBits((uint)pad, 8);

            byte[] allCodewords = AddEccAndInterleave(bb.ToBytes(), version, ecl);
            return new QrMatrix(version, ecl, allCodewords);
        }

        public static Bitmap RenderToBitmap(string text, int targetSize)
        {
            QrMatrix qr;
            try { qr = EncodeText(text, Ecc.Medium); }
            catch { qr = EncodeText(text, Ecc.Low); }

            const int quiet = 4;
            int totalModules = qr.Size + quiet * 2;
            int scale = Math.Max(2, targetSize / totalModules);
            int imgSize = totalModules * scale;

            var bmp = new Bitmap(imgSize, imgSize);
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.White);
                for (int y = 0; y < qr.Size; y++)
                {
                    for (int x = 0; x < qr.Size; x++)
                    {
                        if (qr.GetModule(x, y))
                            g.FillRectangle(Brushes.Black, (x + quiet) * scale, (y + quiet) * scale, scale, scale);
                    }
                }
            }
            return bmp;
        }
    }

    // =======================================================================
    // Export URI & Google Authenticator Migration Protobuf Encoder
    // =======================================================================
    public static class OtpExport
    {
        public static string BuildOtpAuthUri(OtpItem item, string plainSecret)
        {
            string cleanSecret = Totp.CleanSecret(plainSecret).TrimEnd('=');
            string issuer = (item.Issuer ?? "").Trim();
            string name = (item.Name ?? "").Trim();
            string label = !string.IsNullOrEmpty(issuer)
                ? Uri.EscapeDataString(issuer) + ":" + Uri.EscapeDataString(name)
                : Uri.EscapeDataString(name);

            string algo = (item.Algorithm ?? "sha1").Trim().ToUpperInvariant();
            var parts = new List<string>();
            parts.Add("secret=" + Uri.EscapeDataString(cleanSecret));
            if (!string.IsNullOrEmpty(issuer))
                parts.Add("issuer=" + Uri.EscapeDataString(issuer));
            parts.Add("algorithm=" + Uri.EscapeDataString(algo));
            parts.Add("digits=" + item.Digits);
            parts.Add("period=" + item.Period);
            return "otpauth://totp/" + label + "?" + string.Join("&", parts.ToArray());
        }

        private static void WriteVarint(Stream s, ulong value)
        {
            while (value >= 0x80)
            {
                s.WriteByte((byte)((value & 0x7F) | 0x80));
                value >>= 7;
            }
            s.WriteByte((byte)value);
        }

        private static void WriteBytesField(Stream s, int fieldNumber, byte[] data)
        {
            WriteVarint(s, (ulong)((fieldNumber << 3) | 2));
            WriteVarint(s, (ulong)data.Length);
            s.Write(data, 0, data.Length);
        }

        private static void WriteVarintField(Stream s, int fieldNumber, ulong value)
        {
            WriteVarint(s, (ulong)(fieldNumber << 3));
            WriteVarint(s, value);
        }

        public static byte[] EncodeOtpParameters(OtpItem item, string plainSecret)
        {
            byte[] secretBytes = Totp.Base32Decode(plainSecret);
            try
            {
                using (var ms = new MemoryStream())
                {
                    WriteBytesField(ms, 1, secretBytes);

                    string name = (item.Name ?? "").Trim();
                    if (!string.IsNullOrEmpty(name))
                        WriteBytesField(ms, 2, Encoding.UTF8.GetBytes(name));

                    string issuer = (item.Issuer ?? "").Trim();
                    if (!string.IsNullOrEmpty(issuer))
                        WriteBytesField(ms, 3, Encoding.UTF8.GetBytes(issuer));

                    string alg = (item.Algorithm ?? "sha1").Trim().ToLowerInvariant();
                    ulong algEnum = 1;
                    if (alg == "sha256") algEnum = 2;
                    else if (alg == "sha512") algEnum = 3;
                    WriteVarintField(ms, 4, algEnum);

                    ulong digEnum = item.Digits == 8 ? 2UL : 1UL;
                    WriteVarintField(ms, 5, digEnum);
                    WriteVarintField(ms, 6, 2); // OTP_TYPE_TOTP
                    return ms.ToArray();
                }
            }
            finally
            {
                Array.Clear(secretBytes, 0, secretBytes.Length);
            }
        }

        public static List<string> BuildMigrationUris(List<byte[]> paramPayloads, out List<int> batchCounts)
        {
            const int maxPerBatch = 5;
            const int maxBatchBytes = 350;

            var batches = new List<List<byte[]>>();
            var current = new List<byte[]>();
            int currentBytes = 0;

            for (int i = 0; i < paramPayloads.Count; i++)
            {
                byte[] p = paramPayloads[i];
                if (current.Count > 0 && (current.Count >= maxPerBatch || currentBytes + p.Length + 4 > maxBatchBytes))
                {
                    batches.Add(current);
                    current = new List<byte[]>();
                    currentBytes = 0;
                }
                current.Add(p);
                currentBytes += p.Length + 4;
            }
            if (current.Count > 0) batches.Add(current);

            byte[] rand = new byte[4];
            using (var rng = new RNGCryptoServiceProvider()) rng.GetBytes(rand);
            int batchId = (BitConverter.ToInt32(rand, 0) & 0x7FFFFFFF);
            if (batchId == 0) batchId = 1;

            var uris = new List<string>();
            batchCounts = new List<int>();
            int batchSize = batches.Count;
            for (int i = 0; i < batchSize; i++)
            {
                using (var ms = new MemoryStream())
                {
                    foreach (byte[] p in batches[i])
                        WriteBytesField(ms, 1, p);
                    WriteVarintField(ms, 2, 2); // Payload version 2 (Google Authenticator & Aegis)
                    WriteVarintField(ms, 3, (ulong)batchSize);
                    WriteVarintField(ms, 4, (ulong)i);
                    WriteVarintField(ms, 5, (ulong)(uint)batchId);

                    string b64 = Convert.ToBase64String(ms.ToArray());
                    uris.Add("otpauth-migration://offline?data=" + Uri.EscapeDataString(b64));
                    batchCounts.Add(batches[i].Count);
                }
            }
            return uris;
        }

        internal class MigrationBatchResult
        {
            public List<MainForm.ParsedOtpAuthUri> Items;
            public int SkippedHotp;
            public int SkippedUnsupportedAlg;
            public int BatchSize;
            public int BatchIndex;
        }

        private static ulong ReadVarint(byte[] buf, ref int pos, int end)
        {
            ulong val = 0;
            int shift = 0;
            while (pos < end)
            {
                byte b = buf[pos++];
                val |= (ulong)(b & 0x7F) << shift;
                if ((b & 0x80) == 0) return val;
                shift += 7;
                if (shift > 63) throw new FormatException("Varint terlalu panjang.");
            }
            throw new FormatException("Payload migration terpotong.");
        }

        private static void SkipProtoField(byte[] buf, ref int pos, int end, int wireType)
        {
            if (wireType == 0) ReadVarint(buf, ref pos, end);
            else if (wireType == 1)
            {
                if (end - pos < 8) throw new FormatException("Payload migration terpotong.");
                pos += 8;
            }
            else if (wireType == 2)
            {
                int len = checked((int)ReadVarint(buf, ref pos, end));
                if (len < 0 || pos + len > end) throw new FormatException("Payload migration terpotong.");
                pos += len;
            }
            else if (wireType == 5)
            {
                if (end - pos < 4) throw new FormatException("Payload migration terpotong.");
                pos += 4;
            }
            else
            {
                throw new FormatException("Wire type protobuf tidak didukung.");
            }
        }

        private static MainForm.ParsedOtpAuthUri DecodeOtpParameters(byte[] buf, int start, int end, ref int skippedHotp, ref int skippedUnsupportedAlg)
        {
            byte[] secretBytes = null;
            string name = "";
            string issuer = "";
            int algCode = 1;
            int digitCode = 1;
            int otpType = 2;

            int pos = start;
            while (pos < end)
            {
                ulong tag = ReadVarint(buf, ref pos, end);
                int fieldNum = (int)(tag >> 3);
                int wireType = (int)(tag & 7);

                if (fieldNum == 1 && wireType == 2)
                {
                    int len = checked((int)ReadVarint(buf, ref pos, end));
                    if (len < 0 || pos + len > end) throw new FormatException("Data secret terpotong.");
                    secretBytes = new byte[len];
                    Buffer.BlockCopy(buf, pos, secretBytes, 0, len);
                    pos += len;
                }
                else if (fieldNum == 2 && wireType == 2)
                {
                    int len = checked((int)ReadVarint(buf, ref pos, end));
                    if (len < 0 || pos + len > end) throw new FormatException("Data name terpotong.");
                    name = Encoding.UTF8.GetString(buf, pos, len);
                    pos += len;
                }
                else if (fieldNum == 3 && wireType == 2)
                {
                    int len = checked((int)ReadVarint(buf, ref pos, end));
                    if (len < 0 || pos + len > end) throw new FormatException("Data issuer terpotong.");
                    issuer = Encoding.UTF8.GetString(buf, pos, len);
                    pos += len;
                }
                else if (fieldNum == 4 && wireType == 0)
                {
                    algCode = (int)ReadVarint(buf, ref pos, end);
                }
                else if (fieldNum == 5 && wireType == 0)
                {
                    digitCode = (int)ReadVarint(buf, ref pos, end);
                }
                else if (fieldNum == 6 && wireType == 0)
                {
                    otpType = (int)ReadVarint(buf, ref pos, end);
                }
                else
                {
                    SkipProtoField(buf, ref pos, end, wireType);
                }
            }

            if (otpType == 1)
            {
                skippedHotp++;
                return null;
            }

            if (secretBytes == null || secretBytes.Length == 0)
                return null;

            string alg;
            if (algCode == 2) alg = "SHA256";
            else if (algCode == 3) alg = "SHA512";
            else if (algCode == 4)
            {
                skippedUnsupportedAlg++;
                return null;
            }
            else alg = "SHA1";

            string trimmedName = (name ?? "").Trim();
            string trimmedIssuer = (issuer ?? "").Trim();
            int colonIdx = trimmedName.IndexOf(':');
            if (colonIdx >= 0)
            {
                string labelPrefix = trimmedName.Substring(0, colonIdx).Trim();
                string labelRest = trimmedName.Substring(colonIdx + 1).Trim();
                if (string.IsNullOrEmpty(trimmedIssuer) && !string.IsNullOrEmpty(labelPrefix))
                    trimmedIssuer = labelPrefix;
                if (!string.IsNullOrEmpty(labelRest))
                    trimmedName = labelRest;
            }
            if (string.IsNullOrEmpty(trimmedName) && !string.IsNullOrEmpty(trimmedIssuer))
                trimmedName = trimmedIssuer;

            return new MainForm.ParsedOtpAuthUri
            {
                AccountName = trimmedName,
                Issuer = trimmedIssuer,
                Secret = Totp.Base32Encode(secretBytes),
                Digits = (digitCode == 2) ? 8 : 6,
                Period = 30,
                Algorithm = alg
            };
        }

        internal static bool TryDecodeMigrationUri(string rawUri, out MigrationBatchResult result, out string error)
        {
            result = null;
            error = null;
            string trimmed = (rawUri ?? "").Trim();
            if (!trimmed.StartsWith("otpauth-migration://", StringComparison.OrdinalIgnoreCase))
                return false;

            try
            {
                var uri = new Uri(trimmed);
                string q = uri.Query.TrimStart('?');
                string dataB64 = null;
                foreach (string part in q.Split(new[] { '&' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    string[] kv = part.Split(new[] { '=' }, 2);
                    if (kv.Length == 2 && string.Equals(kv[0].Trim(), "data", StringComparison.OrdinalIgnoreCase))
                    {
                        dataB64 = Uri.UnescapeDataString(kv[1]).Trim().Replace(" ", "+").Replace('-', '+').Replace('_', '/');
                        break;
                    }
                }

                if (string.IsNullOrEmpty(dataB64))
                {
                    error = "Payload QR migration tidak memiliki parameter data.";
                    return false;
                }

                int mod4 = dataB64.Length % 4;
                if (mod4 != 0) dataB64 += new string('=', 4 - mod4);
                byte[] payloadBytes = Convert.FromBase64String(dataB64);

                var res = new MigrationBatchResult { Items = new List<MainForm.ParsedOtpAuthUri>() };
                int pos = 0;
                int end = payloadBytes.Length;
                while (pos < end)
                {
                    ulong tag = ReadVarint(payloadBytes, ref pos, end);
                    int fieldNum = (int)(tag >> 3);
                    int wireType = (int)(tag & 7);

                    if (fieldNum == 1 && wireType == 2)
                    {
                        int len = checked((int)ReadVarint(payloadBytes, ref pos, end));
                        if (len < 0 || pos + len > end) throw new FormatException("Entri OTP migration terpotong.");
                        int subStart = pos;
                        pos += len;
                        var entry = DecodeOtpParameters(payloadBytes, subStart, subStart + len, ref res.SkippedHotp, ref res.SkippedUnsupportedAlg);
                        if (entry != null) res.Items.Add(entry);
                    }
                    else if (fieldNum == 3 && wireType == 0)
                    {
                        res.BatchSize = (int)ReadVarint(payloadBytes, ref pos, end);
                    }
                    else if (fieldNum == 4 && wireType == 0)
                    {
                        res.BatchIndex = (int)ReadVarint(payloadBytes, ref pos, end);
                    }
                    else
                    {
                        SkipProtoField(payloadBytes, ref pos, end, wireType);
                    }
                }

                result = res;
                return true;
            }
            catch (Exception ex)
            {
                error = "Gagal membaca QR Google migration: " + ex.Message;
                return false;
            }
        }
    }

    // =======================================================================
    // DirectShow Native Webcam Capture + ZXing QR Decoder (Zero-External-CAM-DLL)
    // =======================================================================
    public class CameraDevice
    {
        public int Index;
        public string Name;
        public override string ToString() { return Name; }
    }

    internal static class QrDecoder
    {
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static string DecodeQrText(Bitmap bmp)
        {
            if (bmp == null) return null;
            var reader = new ZXing.BarcodeReader();
            reader.AutoRotate = true;
            reader.Options = new ZXing.Common.DecodingOptions
            {
                TryHarder = true,
                TryInverted = true,
                PossibleFormats = new List<ZXing.BarcodeFormat> { ZXing.BarcodeFormat.QR_CODE }
            };
            ZXing.Result res = reader.Decode(bmp);
            return res != null ? res.Text : null;
        }
    }

    internal sealed class NativeCamera : IDisposable
    {
        private static readonly Guid CLSID_SystemDeviceEnum = new Guid("62BE5D10-60EB-11D0-BD3B-00A0C911CE86");
        private static readonly Guid CLSID_VideoInputDeviceCategory = new Guid("860BB310-5D01-11D0-BD3B-00A0C911CE86");
        private static readonly Guid CLSID_FilterGraph = new Guid("E436EBB3-524F-11CE-9F53-0020AF0BA770");
        private static readonly Guid CLSID_CaptureGraphBuilder2 = new Guid("BF87B6E1-8C27-11D0-B3F0-00AA003761C5");
        private static readonly Guid CLSID_SampleGrabber = new Guid("C1F400A0-3F08-11D3-911B-00C04F799883");
        private static readonly Guid CLSID_SampleGrabberAlt = new Guid("C1F400A0-3F08-11D3-9F0B-006008039E37");
        private static readonly Guid CLSID_NullRenderer = new Guid("C1F400A4-3F08-11D3-911B-00C04F799883");
        private static readonly Guid CLSID_NullRendererAlt = new Guid("C1F400A4-3F08-11D3-9F0B-006008039E37");
        private static readonly Guid IID_IPropertyBag = new Guid("55272A00-42CB-11CE-8135-00AA004BB851");
        private static readonly Guid IID_IBaseFilter = new Guid("56a86895-0ad4-11ce-b03a-0020af0ba770");
        private static readonly Guid PIN_CATEGORY_CAPTURE = new Guid("FB6C4281-0353-11D1-905F-0000C0CC16BA");
        private static readonly Guid PIN_CATEGORY_PREVIEW = new Guid("FB6C4282-0353-11D1-905F-0000C0CC16BA");
        private static readonly Guid MEDIATYPE_Video = new Guid("73646976-0000-0010-8000-00AA00389B71");
        private static readonly Guid MEDIASUBTYPE_RGB24 = new Guid("e436eb7d-524f-11ce-9f53-0020af0ba770");
        private static readonly Guid FORMAT_VideoInfo = new Guid("05589f80-c356-11ce-bf01-00aa0055595a");

        [DllImport("ole32.dll")]
        private static extern int CreateBindCtx(uint reserved, out IBindCtx ppbc);

        [ComImport, Guid("29840822-5B84-11D0-BD3B-00A0C911CE86"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface ICreateDevEnum
        {
            [PreserveSig]
            int CreateClassEnumerator([In] ref Guid clsidDeviceClass, [Out] out IEnumMoniker ppEnumMoniker, [In] int dwFlags);
        }

        [ComImport, Guid("55272A00-42CB-11CE-8135-00AA004BB851"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IPropertyBag
        {
            [PreserveSig]
            int Read([In, MarshalAs(UnmanagedType.LPWStr)] string pszPropName, [In, Out, MarshalAs(UnmanagedType.Struct)] ref object pVar, [In] IntPtr pErrorLog);
            [PreserveSig]
            int Write([In, MarshalAs(UnmanagedType.LPWStr)] string pszPropName, [In, MarshalAs(UnmanagedType.Struct)] ref object pVar);
        }

        [ComImport, Guid("56a86895-0ad4-11ce-b03a-0020af0ba770"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IBaseFilter
        {
            [PreserveSig] int GetClassID(out Guid pClassID);
            [PreserveSig] int Stop();
            [PreserveSig] int Pause();
            [PreserveSig] int Run(long tStart);
            [PreserveSig] int GetState(int dwMilliSecTimeout, out int pState);
            [PreserveSig] int SetSyncSource([In] IntPtr pClock);
            [PreserveSig] int GetSyncSource(out IntPtr pClock);
            [PreserveSig] int EnumPins(out IntPtr ppEnum);
            [PreserveSig] int FindPin([In, MarshalAs(UnmanagedType.LPWStr)] string id, out IntPtr ppPin);
            [PreserveSig] int QueryFilterInfo(IntPtr pInfo);
            [PreserveSig] int JoinFilterGraph([In] IGraphBuilder pGraph, [In, MarshalAs(UnmanagedType.LPWStr)] string pName);
            [PreserveSig] int QueryVendorInfo(out IntPtr pVendorInfo);
        }

        [ComImport, Guid("56a868a9-0ad4-11ce-b03a-0020af0ba770"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IGraphBuilder
        {
            [PreserveSig] int AddFilter([In] IBaseFilter pFilter, [In, MarshalAs(UnmanagedType.LPWStr)] string pName);
            [PreserveSig] int RemoveFilter([In] IBaseFilter pFilter);
            [PreserveSig] int EnumFilters(out IntPtr ppEnum);
            [PreserveSig] int FindFilterByName([In, MarshalAs(UnmanagedType.LPWStr)] string pName, out IBaseFilter ppFilter);
            [PreserveSig] int ConnectDirect([In] IntPtr ppinOut, [In] IntPtr ppinIn, [In] IntPtr pmt);
            [PreserveSig] int Reconnect([In] IntPtr ppin);
            [PreserveSig] int Disconnect([In] IntPtr ppin);
            [PreserveSig] int SetDefaultSyncSource();
            [PreserveSig] int Connect([In] IntPtr ppinOut, [In] IntPtr ppinIn);
            [PreserveSig] int Render([In] IntPtr ppinOut);
            [PreserveSig] int RenderFile([In, MarshalAs(UnmanagedType.LPWStr)] string lpcwstrFile, [In, MarshalAs(UnmanagedType.LPWStr)] string lpcwstrPlayList);
            [PreserveSig] int AddSourceFilter([In, MarshalAs(UnmanagedType.LPWStr)] string lpcwstrFileName, [In, MarshalAs(UnmanagedType.LPWStr)] string lpcwstrFilterName, out IBaseFilter ppFilter);
            [PreserveSig] int SetLogFile([In] IntPtr hFile);
            [PreserveSig] int Abort();
            [PreserveSig] int ShouldOperationContinue();
        }

        [ComImport, Guid("93E5A4E0-2D50-11D2-ABFA-00A0C9C6E38D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface ICaptureGraphBuilder2
        {
            [PreserveSig] int SetFiltergraph([In] IGraphBuilder pfg);
            [PreserveSig] int GetFiltergraph(out IGraphBuilder ppfg);
            [PreserveSig] int SetOutputFileName([In] ref Guid pType, [In, MarshalAs(UnmanagedType.LPWStr)] string lpwstrFile, out IBaseFilter ppf, out IntPtr ppSink);
            [PreserveSig] int FindInterface([In] IntPtr pCategory, [In] IntPtr pType, [In] IBaseFilter pf, [In] ref Guid riid, out IntPtr ppint);
            [PreserveSig] int RenderStream([In] IntPtr pCategory, [In] IntPtr pType, [In, MarshalAs(UnmanagedType.IUnknown)] object pSource, [In] IBaseFilter pfCompressor, [In] IBaseFilter pfRenderer);
            [PreserveSig] int ControlStream([In] IntPtr pCategory, [In] IntPtr pType, [In] IBaseFilter pFilter, [In] IntPtr pstart, [In] IntPtr pstop, ushort wStartCookie, ushort wStopCookie);
            [PreserveSig] int AllocCapFile([In, MarshalAs(UnmanagedType.LPWStr)] string lpwstrFile, long dwlSize);
            [PreserveSig] int CopyCaptureFile([In, MarshalAs(UnmanagedType.LPWStr)] string lpwstrOld, [In, MarshalAs(UnmanagedType.LPWStr)] string lpwstrNew, int fAllowEscAbort, [In] IntPtr pCallback);
            [PreserveSig] int FindPin([In, MarshalAs(UnmanagedType.IUnknown)] object pSource, int pindir, [In] IntPtr pCategory, [In] IntPtr pType, [In, MarshalAs(UnmanagedType.Bool)] bool fUnconnected, int num, out IntPtr ppPin);
        }

        [ComImport, Guid("56A868B1-0AD4-11CE-B03A-0020AF0BA770"), InterfaceType(ComInterfaceType.InterfaceIsDual)]
        private interface IMediaControl
        {
            [PreserveSig] int Run();
            [PreserveSig] int Pause();
            [PreserveSig] int Stop();
            [PreserveSig] int GetState(int msTimeout, out int pfs);
            [PreserveSig] int RenderFile([In, MarshalAs(UnmanagedType.BStr)] string strFilename);
            [PreserveSig] int AddSourceFilter([In, MarshalAs(UnmanagedType.BStr)] string strFilename, out object ppUnk);
            [PreserveSig] int get_FilterCollection(out IntPtr ppUnk);
            [PreserveSig] int get_RegFilterCollection(out IntPtr ppUnk);
            [PreserveSig] int StopWhenReady();
        }

        [ComImport, Guid("0579154A-2B53-4994-B0D0-E773148EFF85"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        internal interface ISampleGrabberCB
        {
            [PreserveSig] int SampleCB(double SampleTime, IntPtr pSample);
            [PreserveSig] int BufferCB(double SampleTime, IntPtr pBuffer, int BufferLen);
        }

        [ComImport, Guid("6B652FFF-11FE-4FCE-92AD-0266B5D7C78F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface ISampleGrabber
        {
            [PreserveSig] int SetOneShot([In, MarshalAs(UnmanagedType.Bool)] bool OneShot);
            [PreserveSig] int SetMediaType([In, MarshalAs(UnmanagedType.LPStruct)] AMMediaType pmt);
            [PreserveSig] int GetConnectedMediaType([Out, MarshalAs(UnmanagedType.LPStruct)] AMMediaType pmt);
            [PreserveSig] int SetBufferSamples([In, MarshalAs(UnmanagedType.Bool)] bool BufferThem);
            [PreserveSig] int GetCurrentBuffer(ref int pBufferSize, IntPtr pBuffer);
            [PreserveSig] int GetCurrentSample(out IntPtr ppSample);
            [PreserveSig] int SetCallback(ISampleGrabberCB pCallback, int WhichMethodToCallback);
        }

        [StructLayout(LayoutKind.Sequential)]
        private class AMMediaType
        {
            public Guid majorType;
            public Guid subType;
            [MarshalAs(UnmanagedType.Bool)] public bool fixedSizeSamples;
            [MarshalAs(UnmanagedType.Bool)] public bool temporalCompression;
            public int sampleSize;
            public Guid formatType;
            public IntPtr unkPtr;
            public int formatSize;
            public IntPtr formatPtr;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct TagRect
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct BitmapInfoHeader
        {
            public int Size;
            public int Width;
            public int Height;
            public short Planes;
            public short BitCount;
            public int Compression;
            public int ImageSize;
            public int XPelsPerMeter;
            public int YPelsPerMeter;
            public int ClrUsed;
            public int ClrImportant;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct VideoInfoHeader
        {
            public TagRect SourceRect;
            public TagRect TargetRect;
            public int BitRate;
            public int BitErrorRate;
            public long AvgTimePerFrame;
            public BitmapInfoHeader BmiHeader;
        }

        [ComVisible(true)]
        internal sealed class GrabberCallback : ISampleGrabberCB
        {
            private readonly NativeCamera owner;
            public GrabberCallback(NativeCamera owner) { this.owner = owner; }
            public int SampleCB(double sampleTime, IntPtr pSample) { return 0; }
            public int BufferCB(double sampleTime, IntPtr pBuffer, int bufferLen)
            {
                return owner.OnBuffer(pBuffer, bufferLen);
            }
        }

        private readonly object frameLock = new object();
        private volatile bool stopping;
        private int frameWidth;
        private int frameHeight;
        private int rawFrameHeight;
        private int srcStride;
        private byte[] latestFrame;
        private byte[] scratchCopy;
        private long frameSeq;

        private object graphObj;
        private object captureObj;
        private object sourceObj;
        private object grabberObj;
        private object nullRendererObj;
        private ISampleGrabber sampleGrabber;
        private IMediaControl mediaControl;
        private GrabberCallback activeCallback;

        public bool IsRunning { get { return mediaControl != null && !stopping; } }

        private static void FreeAMMediaType(AMMediaType mt)
        {
            if (mt == null) return;
            if (mt.formatPtr != IntPtr.Zero)
            {
                Marshal.FreeCoTaskMem(mt.formatPtr);
                mt.formatPtr = IntPtr.Zero;
            }
            if (mt.unkPtr != IntPtr.Zero)
            {
                Marshal.Release(mt.unkPtr);
                mt.unkPtr = IntPtr.Zero;
            }
        }

        private static void ReleaseCom(ref object comObj)
        {
            if (comObj != null)
            {
                try { Marshal.FinalReleaseComObject(comObj); }
                catch { }
                comObj = null;
            }
        }

        private static object CreateCom(params Guid[] clsids)
        {
            Exception lastErr = null;
            for (int i = 0; i < clsids.Length; i++)
            {
                try
                {
                    Type t = Type.GetTypeFromCLSID(clsids[i], true);
                    return Activator.CreateInstance(t);
                }
                catch (Exception ex)
                {
                    lastErr = ex;
                }
            }
            throw lastErr ?? new InvalidOperationException("Komponen COM DirectShow tidak tersedia.");
        }

        public static List<CameraDevice> GetDevices()
        {
            var result = new List<CameraDevice>();
            object devEnumObj = null;
            IEnumMoniker enumMoniker = null;
            IBindCtx bindCtx = null;

            try
            {
                devEnumObj = CreateCom(CLSID_SystemDeviceEnum);
                var devEnum = (ICreateDevEnum)devEnumObj;
                Guid cat = CLSID_VideoInputDeviceCategory;
                int hr = devEnum.CreateClassEnumerator(ref cat, out enumMoniker, 0);
                if (hr != 0 || enumMoniker == null) return result;

                CreateBindCtx(0, out bindCtx);
                var monikers = new IMoniker[1];
                int idx = 0;
                while (enumMoniker.Next(1, monikers, IntPtr.Zero) == 0 && monikers[0] != null)
                {
                    IMoniker mon = monikers[0];
                    monikers[0] = null;
                    object bagObj = null;
                    try
                    {
                        string name = "Kamera " + (idx + 1);
                        Guid bagId = IID_IPropertyBag;
                        mon.BindToStorage(bindCtx, null, ref bagId, out bagObj);
                        var bag = bagObj as IPropertyBag;
                        if (bag != null)
                        {
                            object val = null;
                            if (bag.Read("FriendlyName", ref val, IntPtr.Zero) == 0 && val != null)
                            {
                                string s = val.ToString().Trim();
                                if (!string.IsNullOrEmpty(s)) name = s;
                            }
                        }
                        result.Add(new CameraDevice { Index = idx, Name = name });
                        idx++;
                    }
                    catch { idx++; }
                    finally
                    {
                        if (bagObj != null) try { Marshal.ReleaseComObject(bagObj); } catch { }
                        try { Marshal.ReleaseComObject(mon); } catch { }
                    }
                }
            }
            catch { }
            finally
            {
                if (bindCtx != null) try { Marshal.ReleaseComObject(bindCtx); } catch { }
                if (enumMoniker != null) try { Marshal.ReleaseComObject(enumMoniker); } catch { }
                ReleaseCom(ref devEnumObj);
            }
            return result;
        }

        private static object BindSourceFilter(int deviceIndex)
        {
            object devEnumObj = null;
            IEnumMoniker enumMoniker = null;
            IBindCtx bindCtx = null;

            try
            {
                devEnumObj = CreateCom(CLSID_SystemDeviceEnum);
                var devEnum = (ICreateDevEnum)devEnumObj;
                Guid cat = CLSID_VideoInputDeviceCategory;
                int hr = devEnum.CreateClassEnumerator(ref cat, out enumMoniker, 0);
                if (hr != 0 || enumMoniker == null)
                    throw new InvalidOperationException("Tidak ada kamera terdeteksi.");

                CreateBindCtx(0, out bindCtx);
                var monikers = new IMoniker[1];
                int idx = 0;
                while (enumMoniker.Next(1, monikers, IntPtr.Zero) == 0 && monikers[0] != null)
                {
                    IMoniker mon = monikers[0];
                    monikers[0] = null;
                    try
                    {
                        if (idx == deviceIndex)
                        {
                            Guid bfGuid = IID_IBaseFilter;
                            object filterObj;
                            mon.BindToObject(bindCtx, null, ref bfGuid, out filterObj);
                            return filterObj;
                        }
                        idx++;
                    }
                    finally
                    {
                        try { Marshal.ReleaseComObject(mon); } catch { }
                    }
                }
                throw new InvalidOperationException("Kamera yang dipilih tidak lagi tersedia.");
            }
            finally
            {
                if (bindCtx != null) try { Marshal.ReleaseComObject(bindCtx); } catch { }
                if (enumMoniker != null) try { Marshal.ReleaseComObject(enumMoniker); } catch { }
                ReleaseCom(ref devEnumObj);
            }
        }

        public void Start(int deviceIndex)
        {
            Stop();
            stopping = false;
            frameSeq = 0;

            GCHandle hCatCap = default(GCHandle);
            GCHandle hCatPrev = default(GCHandle);
            GCHandle hMedVid = default(GCHandle);

            try
            {
                graphObj = CreateCom(CLSID_FilterGraph);
                captureObj = CreateCom(CLSID_CaptureGraphBuilder2);
                var graphBuilder = (IGraphBuilder)graphObj;
                var captureBuilder = (ICaptureGraphBuilder2)captureObj;

                int hr = captureBuilder.SetFiltergraph(graphBuilder);
                if (hr < 0) Marshal.ThrowExceptionForHR(hr);

                sourceObj = BindSourceFilter(deviceIndex);
                var sourceFilter = (IBaseFilter)sourceObj;
                hr = graphBuilder.AddFilter(sourceFilter, "Video Source");
                if (hr < 0) Marshal.ThrowExceptionForHR(hr);

                grabberObj = CreateCom(CLSID_SampleGrabber, CLSID_SampleGrabberAlt);
                var grabberFilter = (IBaseFilter)grabberObj;
                sampleGrabber = (ISampleGrabber)grabberObj;
                hr = graphBuilder.AddFilter(grabberFilter, "Sample Grabber");
                if (hr < 0) Marshal.ThrowExceptionForHR(hr);

                var mt = new AMMediaType
                {
                    majorType = MEDIATYPE_Video,
                    subType = MEDIASUBTYPE_RGB24,
                    formatType = FORMAT_VideoInfo
                };
                hr = sampleGrabber.SetMediaType(mt);
                if (hr < 0) Marshal.ThrowExceptionForHR(hr);

                nullRendererObj = CreateCom(CLSID_NullRenderer, CLSID_NullRendererAlt);
                var nullRenderer = (IBaseFilter)nullRendererObj;
                hr = graphBuilder.AddFilter(nullRenderer, "Null Renderer");
                if (hr < 0) Marshal.ThrowExceptionForHR(hr);

                hCatCap = GCHandle.Alloc(PIN_CATEGORY_CAPTURE.ToByteArray(), GCHandleType.Pinned);
                hCatPrev = GCHandle.Alloc(PIN_CATEGORY_PREVIEW.ToByteArray(), GCHandleType.Pinned);
                hMedVid = GCHandle.Alloc(MEDIATYPE_Video.ToByteArray(), GCHandleType.Pinned);

                hr = captureBuilder.RenderStream(hCatCap.AddrOfPinnedObject(), hMedVid.AddrOfPinnedObject(), sourceFilter, grabberFilter, nullRenderer);
                if (hr < 0)
                    hr = captureBuilder.RenderStream(hCatPrev.AddrOfPinnedObject(), hMedVid.AddrOfPinnedObject(), sourceFilter, grabberFilter, nullRenderer);
                if (hr < 0)
                    hr = captureBuilder.RenderStream(IntPtr.Zero, hMedVid.AddrOfPinnedObject(), sourceFilter, grabberFilter, nullRenderer);
                if (hr < 0) Marshal.ThrowExceptionForHR(hr);

                var connMt = new AMMediaType();
                try
                {
                    hr = sampleGrabber.GetConnectedMediaType(connMt);
                    if (hr < 0) Marshal.ThrowExceptionForHR(hr);
                    if (connMt.formatType != FORMAT_VideoInfo || connMt.formatPtr == IntPtr.Zero ||
                        connMt.formatSize < Marshal.SizeOf(typeof(VideoInfoHeader)))
                        throw new NotSupportedException("Format frame kamera bukan VIDEOINFOHEADER RGB24.");

                    var vih = (VideoInfoHeader)Marshal.PtrToStructure(connMt.formatPtr, typeof(VideoInfoHeader));
                    int w = vih.BmiHeader.Width;
                    int rawH = vih.BmiHeader.Height;
                    int absH = Math.Abs(rawH);
                    if (w <= 0 || absH <= 0)
                        throw new InvalidOperationException("Resolusi frame kamera tidak valid.");

                    frameWidth = w;
                    rawFrameHeight = rawH;
                    frameHeight = absH;
                    srcStride = ((w * 3) + 3) & ~3;
                }
                finally
                {
                    FreeAMMediaType(connMt);
                }

                sampleGrabber.SetBufferSamples(false);
                sampleGrabber.SetOneShot(false);
                activeCallback = new GrabberCallback(this);
                hr = sampleGrabber.SetCallback(activeCallback, 1);
                if (hr < 0) Marshal.ThrowExceptionForHR(hr);

                mediaControl = (IMediaControl)graphObj;
                hr = mediaControl.Run();
                if (hr < 0) Marshal.ThrowExceptionForHR(hr);
            }
            catch
            {
                Stop();
                throw;
            }
            finally
            {
                if (hCatCap.IsAllocated) hCatCap.Free();
                if (hCatPrev.IsAllocated) hCatPrev.Free();
                if (hMedVid.IsAllocated) hMedVid.Free();
            }
        }

        internal int OnBuffer(IntPtr pBuffer, int bufferLen)
        {
            if (stopping || pBuffer == IntPtr.Zero || bufferLen <= 0) return 0;
            int w = frameWidth;
            int h = frameHeight;
            int stride = srcStride;
            if (w <= 0 || h <= 0 || stride <= 0) return 0;

            int expected = stride * h;
            int copyLen = Math.Min(bufferLen, expected);
            if (copyLen <= 0) return 0;

            if (!Monitor.TryEnter(frameLock)) return 0;
            try
            {
                if (stopping) return 0;
                if (latestFrame == null || latestFrame.Length != expected)
                    latestFrame = new byte[expected];
                Marshal.Copy(pBuffer, latestFrame, 0, copyLen);
                frameSeq++;
            }
            catch { }
            finally
            {
                Monitor.Exit(frameLock);
            }
            return 0;
        }

        public Bitmap TryGetLatestBitmap(ref long lastSeq)
        {
            int w, h, rawH, stride, len;
            lock (frameLock)
            {
                if (stopping || latestFrame == null || frameSeq == lastSeq) return null;
                w = frameWidth;
                h = frameHeight;
                rawH = rawFrameHeight;
                stride = srcStride;
                len = latestFrame.Length;
                if (w <= 0 || h <= 0 || len <= 0) return null;
                if (scratchCopy == null || scratchCopy.Length != len)
                    scratchCopy = new byte[len];
                Buffer.BlockCopy(latestFrame, 0, scratchCopy, 0, len);
                lastSeq = frameSeq;
            }

            var bmp = new Bitmap(w, h, PixelFormat.Format24bppRgb);
            BitmapData bd = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);
            try
            {
                bool bottomUp = rawH > 0;
                int rowCopyBytes = Math.Min(stride, Math.Abs(bd.Stride));
                long scan0 = bd.Scan0.ToInt64();
                for (int dstY = 0; dstY < h; dstY++)
                {
                    int srcY = bottomUp ? (h - 1 - dstY) : dstY;
                    int srcOff = srcY * stride;
                    if (srcOff + rowCopyBytes <= len)
                        Marshal.Copy(scratchCopy, srcOff, new IntPtr(scan0 + (long)dstY * bd.Stride), rowCopyBytes);
                }
            }
            finally
            {
                bmp.UnlockBits(bd);
            }
            return bmp;
        }

        public void Stop()
        {
            stopping = true;
            if (mediaControl != null)
            {
                try { mediaControl.Stop(); }
                catch { }
                mediaControl = null;
            }
            if (sampleGrabber != null)
            {
                try { sampleGrabber.SetCallback(null, 1); }
                catch { }
                sampleGrabber = null;
            }
            activeCallback = null;

            ReleaseCom(ref nullRendererObj);
            ReleaseCom(ref grabberObj);
            ReleaseCom(ref sourceObj);
            ReleaseCom(ref captureObj);
            ReleaseCom(ref graphObj);

            lock (frameLock)
            {
                if (latestFrame != null) Array.Clear(latestFrame, 0, latestFrame.Length);
                latestFrame = null;
                if (scratchCopy != null) Array.Clear(scratchCopy, 0, scratchCopy.Length);
                scratchCopy = null;
                frameWidth = 0;
                frameHeight = 0;
                srcStride = 0;
            }
        }

        public void Dispose()
        {
            Stop();
        }
    }

    // =======================================================================
    // Aegis Encrypted Vault Exporter (v1 / db v3, Scrypt + CNG AES-256-GCM)
    // =======================================================================
    public static class AegisExporter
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
        private static extern uint BCryptEncrypt(IntPtr hKey, byte[] pbInput, int cbInput, ref BCRYPT_AUTHENTICATED_CIPHER_MODE_INFO pPaddingInfo, byte[] pbIV, int cbIV, byte[] pbOutput, int cbOutput, out int pcbResult, uint dwFlags);

        [DllImport("bcrypt.dll")]
        private static extern uint BCryptDestroyKey(IntPtr hKey);

        [DllImport("bcrypt.dll")]
        private static extern uint BCryptCloseAlgorithmProvider(IntPtr hAlgorithm, uint dwFlags);

        private static string BytesToHex(byte[] data)
        {
            var sb = new StringBuilder(data.Length * 2);
            for (int i = 0; i < data.Length; i++)
                sb.Append(data[i].ToString("x2"));
            return sb.ToString();
        }

        private static string EscapeJson(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                switch (c)
                {
                    case '\\': sb.Append("\\\\"); break;
                    case '\"': sb.Append("\\\""); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < ' ')
                            sb.Append("\\u" + ((int)c).ToString("x4"));
                        else
                            sb.Append(c);
                        break;
                }
            }
            return sb.ToString();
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

                try
                {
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
                        Array.Clear(u, 0, u.Length);
                        Array.Clear(t, 0, t.Length);
                    }
                    return result;
                }
                finally
                {
                    Array.Clear(saltBlock, 0, saltBlock.Length);
                }
            }
        }

        private static uint RotL(uint a, int b)
        {
            return (a << b) | (a >> (32 - b));
        }

        private static void Salsa20_8(uint[] B, uint[] x)
        {
            unchecked
            {
                Array.Copy(B, 0, x, 0, 16);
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
        }

        private static void BlockMix(uint[] B, int r, uint[] x, uint[] y, uint[] sx)
        {
            Array.Copy(B, (2 * r - 1) * 16, x, 0, 16);
            for (int i = 0; i < 2 * r; i++)
            {
                int bOff = i * 16;
                for (int k = 0; k < 16; k++) x[k] ^= B[bOff + k];
                Salsa20_8(x, sx);
                int yOff = ((i & 1) == 0 ? (i >> 1) : (r + (i >> 1))) * 16;
                Array.Copy(x, 0, y, yOff, 16);
            }
            Array.Copy(y, 0, B, 0, 32 * r);
        }

        private static void ROMix(uint[] X, int r, int N)
        {
            int blockWords = 32 * r;
            uint[] V = new uint[N * blockWords];
            uint[] mx = new uint[16];
            uint[] my = new uint[blockWords];
            uint[] sx = new uint[16];

            try
            {
                for (int i = 0; i < N; i++)
                {
                    Array.Copy(X, 0, V, i * blockWords, blockWords);
                    BlockMix(X, r, mx, my, sx);
                }
                for (int i = 0; i < N; i++)
                {
                    int j = (int)(X[(2 * r - 1) * 16] % (uint)N);
                    int vOff = j * blockWords;
                    for (int k = 0; k < blockWords; k++) X[k] ^= V[vOff + k];
                    BlockMix(X, r, mx, my, sx);
                }
            }
            finally
            {
                Array.Clear(V, 0, V.Length);
                Array.Clear(mx, 0, mx.Length);
                Array.Clear(my, 0, my.Length);
                Array.Clear(sx, 0, sx.Length);
            }
        }

        private static byte[] Scrypt(byte[] password, byte[] salt, int N, int r, int p, int dkLen)
        {
            int blockBytes = 128 * r;
            int blockWords = 32 * r;
            byte[] B = Pbkdf2Sha256(password, salt, 1, p * blockBytes);
            uint[] X = new uint[blockWords];

            try
            {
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
            finally
            {
                Array.Clear(B, 0, B.Length);
                Array.Clear(X, 0, X.Length);
            }
        }

        private static void AesGcmEncrypt(byte[] key, byte[] nonce, byte[] plain, out byte[] cipher, out byte[] tag)
        {
            IntPtr hAlg = IntPtr.Zero;
            IntPtr hKey = IntPtr.Zero;
            byte[] keyObj = null;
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

                keyObj = new byte[objLen];
                status = BCryptGenerateSymmetricKey(hAlg, out hKey, keyObj, keyObj.Length, key, key.Length, 0);
                if (status != 0) throw new CryptographicException("BCryptGenerateSymmetricKey error: 0x" + status.ToString("X"));

                cipher = new byte[plain.Length];
                tag = new byte[16];

                GCHandle hNonce = GCHandle.Alloc(nonce, GCHandleType.Pinned);
                GCHandle hTag = GCHandle.Alloc(tag, GCHandleType.Pinned);
                try
                {
                    var auth = BCRYPT_AUTHENTICATED_CIPHER_MODE_INFO.Create();
                    auth.pbNonce = hNonce.AddrOfPinnedObject();
                    auth.cbNonce = nonce.Length;
                    auth.pbTag = hTag.AddrOfPinnedObject();
                    auth.cbTag = tag.Length;

                    int outLen;
                    status = BCryptEncrypt(hKey, plain, plain.Length, ref auth, null, 0, cipher, cipher.Length, out outLen, 0);
                    if (status != 0) throw new CryptographicException("BCryptEncrypt error: 0x" + status.ToString("X"));

                    if (outLen != cipher.Length)
                    {
                        byte[] trimmed = new byte[outLen];
                        Buffer.BlockCopy(cipher, 0, trimmed, 0, outLen);
                        Array.Clear(cipher, 0, cipher.Length);
                        cipher = trimmed;
                    }
                }
                finally
                {
                    hNonce.Free();
                    hTag.Free();
                }
            }
            finally
            {
                if (keyObj != null) Array.Clear(keyObj, 0, keyObj.Length);
                if (hKey != IntPtr.Zero) BCryptDestroyKey(hKey);
                if (hAlg != IntPtr.Zero) BCryptCloseAlgorithmProvider(hAlg, 0);
            }
        }

        public static byte[] BuildPlainDbUtf8(VaultData vault, byte[] vaultKey)
        {
            var sb = new StringBuilder();
            sb.AppendLine("{");
            sb.AppendLine("  \"version\": 3,");
            sb.AppendLine("  \"entries\": [");

            for (int i = 0; i < vault.Items.Count; i++)
            {
                OtpItem item = vault.Items[i];
                string plain = Crypto.DecryptWithKey(item.EncryptedSecret, item.Iv, vaultKey);
                string cleanSecret = Totp.CleanSecret(plain).TrimEnd('=');
                string algo = (item.Algorithm ?? "sha1").Trim().ToUpperInvariant().Replace("-", "");
                if (algo != "SHA256" && algo != "SHA512") algo = "SHA1";
                int digits = item.Digits > 0 ? item.Digits : 6;
                int period = item.Period > 0 ? item.Period : 30;
                string uuid = Guid.NewGuid().ToString("D");

                sb.AppendLine("    {");
                sb.AppendLine("      \"type\": \"totp\",");
                sb.AppendLine("      \"uuid\": \"" + uuid + "\",");
                sb.AppendLine("      \"name\": \"" + EscapeJson(item.Name ?? "") + "\",");
                sb.AppendLine("      \"issuer\": \"" + EscapeJson(item.Issuer ?? "") + "\",");
                sb.AppendLine("      \"icon\": null,");
                sb.AppendLine("      \"group\": null,");
                sb.AppendLine("      \"favorite\": false,");
                sb.AppendLine("      \"note\": \"\",");
                sb.AppendLine("      \"info\": {");
                sb.AppendLine("        \"secret\": \"" + EscapeJson(cleanSecret) + "\",");
                sb.AppendLine("        \"algo\": \"" + algo + "\",");
                sb.AppendLine("        \"digits\": " + digits + ",");
                sb.AppendLine("        \"period\": " + period);
                sb.AppendLine("      }");
                sb.Append("    }");
                if (i < vault.Items.Count - 1) sb.AppendLine(",");
                else sb.AppendLine();
            }

            sb.AppendLine("  ],");
            sb.AppendLine("  \"groups\": []");
            sb.AppendLine("}");
            return new UTF8Encoding(false).GetBytes(sb.ToString());
        }

        public static string EncryptPlainDbToAegisJson(byte[] plainDbUtf8, byte[] exportPasswordBytes)
        {
            const int scryptN = 32768;
            const int scryptR = 8;
            const int scryptP = 1;

            byte[] masterKey = new byte[32];
            byte[] salt = new byte[32];
            byte[] slotNonce = new byte[12];
            byte[] dbNonce = new byte[12];
            byte[] derivedKey = null;
            byte[] encMasterKey = null;
            byte[] slotTag = null;
            byte[] cipherDb = null;
            byte[] dbTag = null;

            try
            {
                using (var rng = new RNGCryptoServiceProvider())
                {
                    rng.GetBytes(masterKey);
                    rng.GetBytes(salt);
                    rng.GetBytes(slotNonce);
                    rng.GetBytes(dbNonce);
                }

                derivedKey = Scrypt(exportPasswordBytes, salt, scryptN, scryptR, scryptP, 32);
                AesGcmEncrypt(derivedKey, slotNonce, masterKey, out encMasterKey, out slotTag);
                AesGcmEncrypt(masterKey, dbNonce, plainDbUtf8, out cipherDb, out dbTag);

                string slotUuid = Guid.NewGuid().ToString("D");
                var sb = new StringBuilder();
                sb.AppendLine("{");
                sb.AppendLine("  \"version\": 1,");
                sb.AppendLine("  \"header\": {");
                sb.AppendLine("    \"slots\": [");
                sb.AppendLine("      {");
                sb.AppendLine("        \"type\": 1,");
                sb.AppendLine("        \"uuid\": \"" + slotUuid + "\",");
                sb.AppendLine("        \"key\": \"" + BytesToHex(encMasterKey) + "\",");
                sb.AppendLine("        \"key_params\": {");
                sb.AppendLine("          \"nonce\": \"" + BytesToHex(slotNonce) + "\",");
                sb.AppendLine("          \"tag\": \"" + BytesToHex(slotTag) + "\"");
                sb.AppendLine("        },");
                sb.AppendLine("        \"n\": " + scryptN + ",");
                sb.AppendLine("        \"r\": " + scryptR + ",");
                sb.AppendLine("        \"p\": " + scryptP + ",");
                sb.AppendLine("        \"salt\": \"" + BytesToHex(salt) + "\"");
                sb.AppendLine("      }");
                sb.AppendLine("    ],");
                sb.AppendLine("    \"params\": {");
                sb.AppendLine("      \"nonce\": \"" + BytesToHex(dbNonce) + "\",");
                sb.AppendLine("      \"tag\": \"" + BytesToHex(dbTag) + "\"");
                sb.AppendLine("    }");
                sb.AppendLine("  },");
                sb.AppendLine("  \"db\": \"" + Convert.ToBase64String(cipherDb) + "\"");
                sb.AppendLine("}");
                return sb.ToString();
            }
            finally
            {
                Array.Clear(masterKey, 0, masterKey.Length);
                Array.Clear(salt, 0, salt.Length);
                Array.Clear(slotNonce, 0, slotNonce.Length);
                Array.Clear(dbNonce, 0, dbNonce.Length);
                if (derivedKey != null) Array.Clear(derivedKey, 0, derivedKey.Length);
                if (encMasterKey != null) Array.Clear(encMasterKey, 0, encMasterKey.Length);
                if (slotTag != null) Array.Clear(slotTag, 0, slotTag.Length);
                if (cipherDb != null) Array.Clear(cipherDb, 0, cipherDb.Length);
                if (dbTag != null) Array.Clear(dbTag, 0, dbTag.Length);
            }
        }
    }

    // =======================================================================
    // Storage Engine (Atomic JSON write to disk)
    // =======================================================================
    public static class Storage
    {
        private static readonly string AppDir = AppDomain.CurrentDomain.BaseDirectory;
        private static readonly string DataDir = Path.Combine(AppDir, "data");
        private static readonly string VaultPath = Path.Combine(DataDir, "vault.json");
        private static readonly object FileLock = new object();

        public static bool IsSetupDone()
        {
            var v = Load();
            return v != null && !string.IsNullOrEmpty(v.MasterHash) && !string.IsNullOrEmpty(v.Salt);
        }

        public static VaultData Load()
        {
            lock (FileLock)
            {
                if (!File.Exists(VaultPath)) return new VaultData();
                try
                {
                    string json = File.ReadAllText(VaultPath, Encoding.UTF8);
                    return ParseVault(json);
                }
                catch
                {
                    return new VaultData();
                }
            }
        }

        public static void Save(VaultData vault)
        {
            lock (FileLock)
            {
                Directory.CreateDirectory(DataDir);
                string json = SerializeVault(vault);
                string tmp = VaultPath + ".tmp";
                File.WriteAllText(tmp, json, Encoding.UTF8);
                if (File.Exists(VaultPath)) File.Delete(VaultPath);
                File.Move(tmp, VaultPath);
            }
        }

        private static string Escape(string s)
        {
            if (s == null) s = "";
            return s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n").Replace("\r", "");
        }

        private static string SerializeVault(VaultData v)
        {
            var sb = new StringBuilder();
            sb.AppendLine("{");
            sb.AppendLine(string.Format("  \"master_hash\": \"{0}\",", Escape(v.MasterHash)));
            sb.AppendLine(string.Format("  \"salt\": \"{0}\",", Escape(v.Salt)));
            sb.AppendLine(string.Format("  \"auto_lock_5min\": {0},", v.AutoLock5Min ? "true" : "false"));
            sb.AppendLine("  \"items\": [");
            for (int i = 0; i < v.Items.Count; i++)
            {
                var it = v.Items[i];
                sb.AppendLine("    {");
                sb.AppendLine(string.Format("      \"id\": \"{0}\",", Escape(it.Id)));
                sb.AppendLine(string.Format("      \"name\": \"{0}\",", Escape(it.Name)));
                sb.AppendLine(string.Format("      \"issuer\": \"{0}\",", Escape(it.Issuer)));
                sb.AppendLine(string.Format("      \"encrypted_secret\": \"{0}\",", Escape(it.EncryptedSecret)));
                sb.AppendLine(string.Format("      \"iv\": \"{0}\",", Escape(it.Iv)));
                sb.AppendLine(string.Format("      \"digits\": {0},", it.Digits));
                sb.AppendLine(string.Format("      \"period\": {0},", it.Period));
                sb.AppendLine(string.Format("      \"algorithm\": \"{0}\"", Escape(it.Algorithm)));
                sb.Append("    }");
                if (i < v.Items.Count - 1) sb.AppendLine(",");
                else sb.AppendLine();
            }
            sb.AppendLine("  ]");
            sb.AppendLine("}");
            return sb.ToString();
        }

        private static VaultData ParseVault(string json)
        {
            var v = new VaultData();
            v.MasterHash = ExtractString(json, "\"master_hash\"");
            v.Salt = ExtractString(json, "\"salt\"");

            int alIdx = json.IndexOf("\"auto_lock_5min\"");
            if (alIdx != -1)
            {
                int colon = json.IndexOf(":", alIdx);
                if (colon != -1)
                {
                    string sub = json.Substring(colon + 1, Math.Min(10, json.Length - colon - 1)).Trim().ToLowerInvariant();
                    v.AutoLock5Min = !sub.StartsWith("false");
                }
            }
            else
            {
                v.AutoLock5Min = true;
            }

            int itemsStart = json.IndexOf("\"items\"");
            if (itemsStart != -1)
            {
                int arrStart = json.IndexOf("[", itemsStart);
                int arrEnd = json.LastIndexOf("]");
                if (arrStart != -1 && arrEnd > arrStart)
                {
                    string itemsBlock = json.Substring(arrStart + 1, arrEnd - arrStart - 1);
                    string[] rawObjects = itemsBlock.Split(new[] { "}," }, StringSplitOptions.RemoveEmptyEntries);
                    foreach (var raw in rawObjects)
                    {
                        var it = new OtpItem();
                        it.Id = ExtractString(raw, "\"id\"");
                        it.Name = ExtractString(raw, "\"name\"");
                        it.Issuer = ExtractString(raw, "\"issuer\"");
                        it.EncryptedSecret = ExtractString(raw, "\"encrypted_secret\"");
                        it.Iv = ExtractString(raw, "\"iv\"");
                        it.Digits = ExtractInt(raw, "\"digits\"", 6);
                        it.Period = ExtractInt(raw, "\"period\"", 30);
                        it.Algorithm = ExtractString(raw, "\"algorithm\"") ?? "sha1";
                        if (!string.IsNullOrEmpty(it.Name)) v.Items.Add(it);
                    }
                }
            }
            return v;
        }

        private static string ExtractString(string text, string key)
        {
            int idx = text.IndexOf(key);
            if (idx == -1) return null;
            int colon = text.IndexOf(":", idx + key.Length);
            if (colon == -1) return null;
            int startQ = text.IndexOf("\"", colon);
            if (startQ == -1) return null;
            int endQ = text.IndexOf("\"", startQ + 1);
            if (endQ == -1) return null;
            return text.Substring(startQ + 1, endQ - startQ - 1).Replace("\\\"", "\"").Replace("\\\\", "\\");
        }

        private static int ExtractInt(string text, string key, int defaultVal)
        {
            int idx = text.IndexOf(key);
            if (idx == -1) return defaultVal;
            int colon = text.IndexOf(":", idx + key.Length);
            if (colon == -1) return defaultVal;
            int i = colon + 1;
            while (i < text.Length && (char.IsWhiteSpace(text[i]) || text[i] == '\"')) i++;
            int start = i;
            while (i < text.Length && char.IsDigit(text[i])) i++;
            int result;
            if (i > start && int.TryParse(text.Substring(start, i - start), out result))
                return result;
            return defaultVal;
        }
    }

    // =======================================================================
    // UI: Main Form (Ratio 3:4, Futuristic Dark Mode, Centered Cards)
    // =======================================================================
    public class MainForm : Form
    {
        private byte[] derivedKey;
        private byte[] saltBytes;
        private VaultData currentVault;
        private System.Windows.Forms.Timer tickTimer;
        private DateTime lastActivity;
        private NotifyIcon trayIcon;
        private Image appLogo;

        private const string AppVersion = "v1.1.0";

        private Panel contentPanel;
        private TextBox txtSearch;
        private DarkScrollPanel cardsViewport;
        private ContextMenuStrip dashboardMenu;
        private ToolTip dashboardToolTip;
        private List<CardWidgets> orderedCards = new List<CardWidgets>();
        private Dictionary<string, CardWidgets> activeCards = new Dictionary<string, CardWidgets>();

        private class CardWidgets
        {
            public Panel Card;
            public OtpItem Item;
            public Label LblIssuer;
            public Label LblName;
            public Label LblCode;
            public Label LblTimer;
            public ProgressBar Pbar;
            public Button BtnCopy;
            public Button BtnDel;
            public System.Windows.Forms.Timer NameTimer;
            public System.Windows.Forms.Timer CopyTimer;
            public string CurrentCode;
            public long CurrentStep;
        }

        private void ClearDerivedKey()
        {
            if (derivedKey != null)
            {
                Array.Clear(derivedKey, 0, derivedKey.Length);
                derivedKey = null;
            }
        }

        public MainForm()
        {
            // Rasio Lebar 3 : Tinggi 4 (450 x 600)
            this.Text = "OTP Helper";
            this.Size = new Size(450, 600);
            this.MinimumSize = new Size(420, 560);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.FromArgb(15, 17, 26);
            this.ForeColor = Color.White;
            this.Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);

            LoadLogo();
            SetupTray();

            contentPanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(15, 17, 26) };
            this.Controls.Add(contentPanel);

            this.FormClosing += (s, e) =>
            {
                if (e.CloseReason == CloseReason.UserClosing)
                {
                    e.Cancel = true;
                    this.Hide();
                }
            };
            this.FormClosed += (s, e) => DisposeDashboardPopups();

            Application.AddMessageFilter(new ActivityFilter(
                () => lastActivity = DateTime.UtcNow,
                (delta) =>
                {
                    if (cardsViewport != null && !cardsViewport.IsDisposed && cardsViewport.Visible && Form.ActiveForm == this)
                    {
                        Point pt = cardsViewport.PointToClient(Cursor.Position);
                        if (cardsViewport.ClientRectangle.Contains(pt))
                        {
                            int step = (int)Math.Round((-delta / 120.0) * 48);
                            if (step == 0) step = delta > 0 ? -24 : 24;
                            cardsViewport.ScrollBy(step);
                        }
                    }
                }));
            lastActivity = DateTime.UtcNow;

            tickTimer = new System.Windows.Forms.Timer { Interval = 1000 };
            tickTimer.Tick += OnTick;
            tickTimer.Start();

            if (!Storage.IsSetupDone()) ShowSetup();
            else ShowLogin();
        }

        private void LoadLogo()
        {
            try
            {
                Stream stream = null;
                var asm = typeof(Program).Assembly;
                foreach (string res in asm.GetManifestResourceNames())
                {
                    if (res.IndexOf("logo.png", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        stream = asm.GetManifestResourceStream(res);
                        break;
                    }
                }

                if (stream == null)
                {
                    string logoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logo.png");
                    if (File.Exists(logoPath))
                    {
                        byte[] bytes = File.ReadAllBytes(logoPath);
                        stream = new MemoryStream(bytes);
                    }
                }

                if (stream != null)
                {
                    using (stream)
                    {
                        appLogo = Image.FromStream(stream);
                        using (var bmp = new Bitmap(appLogo))
                        {
                            IntPtr hIcon = bmp.GetHicon();
                            this.Icon = Icon.FromHandle(hIcon);
                        }
                    }
                }
            }
            catch { }
        }

        private void SetupTray()
        {
            var menu = new ContextMenuStrip();
            menu.Items.Add("Buka OTP Helper", null, (s, e) => { this.Show(); this.WindowState = FormWindowState.Normal; this.BringToFront(); });
            menu.Items.Add("Kunci", null, (s, e) => LockApp());
            menu.Items.Add("-");
            menu.Items.Add("Keluar", null, (s, e) => { trayIcon.Visible = false; Application.Exit(); });

            trayIcon = new NotifyIcon
            {
                Text = "OTP Helper",
                Icon = this.Icon ?? SystemIcons.Shield,
                ContextMenuStrip = menu,
                Visible = true
            };
            trayIcon.DoubleClick += (s, e) => { this.Show(); this.WindowState = FormWindowState.Normal; this.BringToFront(); };
        }

        private void ClearCardTimers()
        {
            foreach (var cw in orderedCards)
            {
                if (cw.NameTimer != null) { cw.NameTimer.Stop(); cw.NameTimer.Dispose(); }
                if (cw.CopyTimer != null) { cw.CopyTimer.Stop(); cw.CopyTimer.Dispose(); }
            }
        }

        private void DisposeDashboardPopups()
        {
            if (dashboardMenu != null) { dashboardMenu.Dispose(); dashboardMenu = null; }
            if (dashboardToolTip != null) { dashboardToolTip.Dispose(); dashboardToolTip = null; }
        }

        private void ClearContent()
        {
            ClearCardTimers();
            DisposeDashboardPopups();
            cardsViewport = null;
            orderedCards.Clear();
            activeCards.Clear();
            contentPanel.Controls.Clear();
        }

        // --- Screen: Setup Master Password ---
        private void ShowSetup()
        {
            ClearContent();
            var p = new Panel { Size = new Size(360, 390), BackColor = Color.FromArgb(23, 26, 40) };
            p.Location = new Point((contentPanel.Width - p.Width) / 2, (contentPanel.Height - p.Height) / 2);
            contentPanel.Resize += (s, e) => p.Location = new Point((contentPanel.Width - p.Width) / 2, (contentPanel.Height - p.Height) / 2);
            p.HandleCreated += (s, e) => UIUtils.SetRounded(p, 20);
            p.Resize += (s, e) => UIUtils.SetRounded(p, 20);

            int topY = 20;
            if (appLogo != null)
            {
                var pic = new PictureBox
                {
                    Image = appLogo,
                    SizeMode = PictureBoxSizeMode.Zoom,
                    Size = new Size(48, 48),
                    Location = new Point((p.Width - 48) / 2, topY)
                };
                p.Controls.Add(pic);
                topY += 56;
            }

            var lblTitle = new Label { Text = "OTP Helper Setup", Font = new Font("Segoe UI", 14, FontStyle.Bold), AutoSize = true, Location = new Point((p.Width - 170) / 2, topY), ForeColor = Color.White };
            topY += 28;

            var lblSub = new Label { Text = "Buat Master Password untuk mengenkripsi vault OTP Anda.", ForeColor = Color.FromArgb(148, 163, 184), AutoSize = false, Size = new Size(310, 32), Location = new Point(27, topY), Font = new Font("Segoe UI", 8.5f), TextAlign = ContentAlignment.TopCenter };
            topY += 38;

            var lblPw = new Label { Text = "Master Password (min. 6 karakter):", Location = new Point(27, topY), AutoSize = true, ForeColor = Color.FromArgb(203, 213, 225), Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            topY += 22;
            var txtPw = new TextBox { UseSystemPasswordChar = true, Width = 306, Location = new Point(27, topY), BackColor = Color.FromArgb(32, 36, 54), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
            topY += 34;

            var lblCf = new Label { Text = "Konfirmasi Password:", Location = new Point(27, topY), AutoSize = true, ForeColor = Color.FromArgb(203, 213, 225), Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            topY += 22;
            var txtCf = new TextBox { UseSystemPasswordChar = true, Width = 306, Location = new Point(27, topY), BackColor = Color.FromArgb(32, 36, 54), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
            topY += 32;

            var lblErr = new Label { ForeColor = Color.FromArgb(248, 113, 113), AutoSize = true, Location = new Point(27, topY), Font = new Font("Segoe UI", 8.5f) };
            topY += 24;

            var btn = new Button { Text = "Buat Master Password", Width = 306, Height = 42, Location = new Point(27, topY), BackColor = Color.FromArgb(37, 99, 235), FlatStyle = FlatStyle.Flat, ForeColor = Color.White, Font = new Font("Segoe UI", 10, FontStyle.Bold), Cursor = Cursors.Hand };
            btn.FlatAppearance.BorderSize = 0;
            btn.HandleCreated += (s, e) => UIUtils.SetRounded(btn, 14);

            btn.Click += (s, e) =>
            {
                if (txtPw.Text.Length < 6) { lblErr.Text = "Minimal 6 karakter."; return; }
                if (txtPw.Text != txtCf.Text) { lblErr.Text = "Konfirmasi password tidak cocok."; return; }

                byte[] salt = new byte[32];
                using (var rng = new RNGCryptoServiceProvider()) rng.GetBytes(salt);
                string hash = Crypto.HashPassword(txtPw.Text, salt);

                var v = new VaultData { MasterHash = hash, Salt = Convert.ToBase64String(salt) };
                Storage.Save(v);

                ClearDerivedKey();
                derivedKey = Crypto.DeriveKey(txtPw.Text, salt);
                saltBytes = salt;
                ShowDashboard();
            };

            p.Controls.AddRange(new Control[] { lblTitle, lblSub, lblPw, txtPw, lblCf, txtCf, lblErr, btn });
            contentPanel.Controls.Add(p);

            var lblFoot = new Label { Text = "2026 © made with ❤️, Tio Multazem", Dock = DockStyle.Bottom, Height = 24, TextAlign = ContentAlignment.MiddleCenter, ForeColor = Color.FromArgb(75, 85, 99), Font = new Font("Segoe UI", 7.5f) };
            contentPanel.Controls.Add(lblFoot);
        }

        // --- Screen: Login ---
        private void ShowLogin()
        {
            ClearContent();
            ClearDerivedKey();

            var p = new Panel { Size = new Size(350, 360), BackColor = Color.FromArgb(23, 26, 40) };
            p.Location = new Point((contentPanel.Width - p.Width) / 2, (contentPanel.Height - p.Height) / 2);
            contentPanel.Resize += (s, e) => p.Location = new Point((contentPanel.Width - p.Width) / 2, (contentPanel.Height - p.Height) / 2);
            p.HandleCreated += (s, e) => UIUtils.SetRounded(p, 20);
            p.Resize += (s, e) => UIUtils.SetRounded(p, 20);

            int topY = 20;
            if (appLogo != null)
            {
                var pic = new PictureBox
                {
                    Image = appLogo,
                    SizeMode = PictureBoxSizeMode.Zoom,
                    Size = new Size(54, 54),
                    Location = new Point((p.Width - 54) / 2, topY)
                };
                p.Controls.Add(pic);
                topY += 62;
            }

            var lblTitle = new Label { Text = "OTP Helper", Font = new Font("Segoe UI", 16, FontStyle.Bold), AutoSize = true, Location = new Point((p.Width - 120) / 2, topY), ForeColor = Color.White };
            topY += 30;

            var lblSub = new Label { Text = "Masukkan master password untuk membuka brankas.", ForeColor = Color.FromArgb(148, 163, 184), AutoSize = false, Size = new Size(300, 24), Location = new Point(27, topY), Font = new Font("Segoe UI", 8.5f), TextAlign = ContentAlignment.TopCenter };
            topY += 32;

            var txtPw = new TextBox { UseSystemPasswordChar = true, Width = 296, Location = new Point(27, topY), BackColor = Color.FromArgb(32, 36, 54), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle, Font = new Font("Segoe UI", 10) };
            topY += 30;

            var initialVault = Storage.Load();
            var chkLock = new CheckBox
            {
                Text = "Kunci 5 menit setelah login",
                Checked = initialVault.AutoLock5Min,
                AutoSize = true,
                Location = new Point(27, topY),
                ForeColor = Color.FromArgb(148, 163, 184),
                Font = new Font("Segoe UI", 8.5f),
                Cursor = Cursors.Hand
            };
            topY += 26;

            var lblErr = new Label { ForeColor = Color.FromArgb(248, 113, 113), AutoSize = true, Location = new Point(27, topY), Font = new Font("Segoe UI", 8.5f) };
            topY += 22;

            var btn = new Button { Text = "Buka Brankas", Width = 296, Height = 42, Location = new Point(27, topY), BackColor = Color.FromArgb(37, 99, 235), FlatStyle = FlatStyle.Flat, ForeColor = Color.White, Font = new Font("Segoe UI", 10, FontStyle.Bold), Cursor = Cursors.Hand };
            btn.FlatAppearance.BorderSize = 0;
            btn.HandleCreated += (s, e) => UIUtils.SetRounded(btn, 14);

            Action doLogin = () =>
            {
                var v = Storage.Load();
                byte[] salt = Convert.FromBase64String(v.Salt);
                if (Crypto.VerifyPassword(txtPw.Text, salt, v.MasterHash))
                {
                    v.AutoLock5Min = chkLock.Checked;
                    Storage.Save(v);
                    currentVault = v;

                    ClearDerivedKey();
                    derivedKey = Crypto.DeriveKey(txtPw.Text, salt);
                    saltBytes = salt;
                    ShowDashboard();
                }
                else
                {
                    lblErr.Text = "Password salah!";
                    txtPw.Clear();
                    txtPw.Focus();
                }
            };

            btn.Click += (s, e) => doLogin();
            txtPw.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; doLogin(); } };

            p.Controls.AddRange(new Control[] { lblTitle, lblSub, txtPw, chkLock, lblErr, btn });
            contentPanel.Controls.Add(p);

            var lblFoot = new Label { Text = "2026 © made with ❤️, Tio Multazem", Dock = DockStyle.Bottom, Height = 24, TextAlign = ContentAlignment.MiddleCenter, ForeColor = Color.FromArgb(75, 85, 99), Font = new Font("Segoe UI", 7.5f) };
            contentPanel.Controls.Add(lblFoot);
            txtPw.Focus();
        }

        // --- Screen: Dashboard ---
        private void ShowDashboard()
        {
            ClearContent();

            var nav = new Panel { Dock = DockStyle.Top, Height = 95, BackColor = Color.FromArgb(20, 23, 34) };

            // Logo & Title
            int brandX = 14;
            if (appLogo != null)
            {
                var picMini = new PictureBox
                {
                    Image = appLogo,
                    SizeMode = PictureBoxSizeMode.Zoom,
                    Size = new Size(26, 26),
                    Location = new Point(14, 12)
                };
                nav.Controls.Add(picMini);
                brandX = 46;
            }

            var brand = new Label { Text = "OTP Helper", Font = new Font("Segoe UI", 12.5f, FontStyle.Bold), AutoSize = true, Location = new Point(brandX, 14), ForeColor = Color.White };

            var btnMenu = new Button { Text = "\u2630", Width = 32, Height = 28, Location = new Point(nav.Width - 80, 12), BackColor = Color.FromArgb(38, 43, 63), FlatStyle = FlatStyle.Flat, ForeColor = Color.White, Font = new Font("Segoe UI", 10.5f, FontStyle.Regular), Cursor = Cursors.Hand };
            btnMenu.FlatAppearance.BorderSize = 0;
            btnMenu.HandleCreated += (s, e) => UIUtils.SetRounded(btnMenu, 10);

            dashboardMenu = new ContextMenuStrip
            {
                Renderer = new ToolStripProfessionalRenderer(new DarkColorTable()),
                ShowImageMargin = false,
                BackColor = Color.FromArgb(24, 28, 42),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9f),
                Padding = new Padding(4)
            };
            var mnuImport = new ToolStripMenuItem("Impor...") { ForeColor = Color.White, Padding = new Padding(6, 4, 10, 4) };
            mnuImport.Click += (s, e) => OpenUnifiedImportDialog();
            var mnuExport = new ToolStripMenuItem("Ekspor...") { ForeColor = Color.White, Padding = new Padding(6, 4, 10, 4) };
            mnuExport.Click += (s, e) => OpenExportWithPasswordPrompt();
            var mnuChPw = new ToolStripMenuItem("Ganti Password...") { ForeColor = Color.White, Padding = new Padding(6, 4, 10, 4) };
            mnuChPw.Click += (s, e) => OpenChangePasswordDialog();
            var mnuAbout = new ToolStripMenuItem("Tentang...") { ForeColor = Color.White, Padding = new Padding(6, 4, 10, 4) };
            mnuAbout.Click += (s, e) => OpenAboutDialog();
            dashboardMenu.Items.Add(mnuImport);
            dashboardMenu.Items.Add(mnuExport);
            dashboardMenu.Items.Add(mnuChPw);
            dashboardMenu.Items.Add(new ToolStripSeparator());
            dashboardMenu.Items.Add(mnuAbout);
            btnMenu.Click += (s, e) =>
            {
                int x = btnMenu.Width - dashboardMenu.GetPreferredSize(Size.Empty).Width;
                dashboardMenu.Show(btnMenu, new Point(x, btnMenu.Height + 4));
            };

            var btnLock = new Button { Text = "🔒", Width = 32, Height = 28, Location = new Point(nav.Width - 44, 12), BackColor = Color.FromArgb(38, 43, 63), FlatStyle = FlatStyle.Flat, ForeColor = Color.White, Cursor = Cursors.Hand };
            btnLock.FlatAppearance.BorderSize = 0;
            btnLock.HandleCreated += (s, e) => UIUtils.SetRounded(btnLock, 10);
            btnLock.Click += (s, e) => LockApp();

            dashboardToolTip = new ToolTip();
            dashboardToolTip.SetToolTip(btnMenu, "Menu (Impor, Ekspor, Password, Tentang)");
            dashboardToolTip.SetToolTip(btnLock, "Kunci Brankas");

            txtSearch = new TextBox { Location = new Point(14, 52), Width = nav.Width - 28, Height = 26, BackColor = Color.FromArgb(28, 32, 48), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle, Font = new Font("Segoe UI", 9.5f) };
            txtSearch.TextChanged += (s, e) => RenderCards();

            nav.Resize += (s, e) =>
            {
                btnMenu.Left = nav.Width - 80;
                btnLock.Left = nav.Width - 44;
                txtSearch.Width = nav.Width - 28;
            };

            nav.Controls.AddRange(new Control[] { brand, btnMenu, btnLock, txtSearch });

            // Scrollable Container for cards (custom dark scrollbar, no horizontal overflow)
            cardsViewport = new DarkScrollPanel { Dock = DockStyle.Fill };
            cardsViewport.Resize += (s, e) => AdjustCardWidths();

            var footerPanel = new Panel { Dock = DockStyle.Bottom, Height = 22, BackColor = Color.FromArgb(15, 17, 26) };
            var lblFoot = new Label { Text = "2026 © made with ❤️, Tio Multazem", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, ForeColor = Color.FromArgb(75, 85, 99), Font = new Font("Segoe UI", 7.5f) };
            footerPanel.Controls.Add(lblFoot);

            contentPanel.Controls.Add(cardsViewport);
            contentPanel.Controls.Add(footerPanel);
            contentPanel.Controls.Add(nav);
            contentPanel.PerformLayout();

            currentVault = Storage.Load();
            RenderCards();
        }

        private void AdjustCardWidths()
        {
            if (cardsViewport == null || orderedCards.Count == 0) return;

            int viewW = cardsViewport.ViewportWidth;
            if (viewW <= 0) return;

            int cardW = Math.Min(390, Math.Max(300, viewW - 24));
            int leftX = Math.Max(12, (viewW - cardW) / 2);
            int y = 10;
            const int cardH = 105;
            const int gap = 12;

            Panel container = cardsViewport.ContentPanel;
            container.SuspendLayout();
            foreach (var cw in orderedCards)
            {
                cw.Card.Bounds = new Rectangle(leftX, y, cardW, cardH);
                cw.LblIssuer.MaximumSize = new Size(cardW - 56, 18);
                cw.LblName.MaximumSize = new Size(cardW - 56, 22);
                cw.BtnDel.Left = cardW - 32;
                cw.BtnCopy.Left = cardW - 90;
                cw.Pbar.Left = cardW - 165;
                cw.LblTimer.Left = cardW - 160;
                UIUtils.SetRounded(cw.Card, 16);
                y += cardH + gap;
            }
            container.ResumeLayout();
            cardsViewport.SetContentHeight(y);
        }

        private void RenderCards()
        {
            if (cardsViewport == null) return;

            ClearCardTimers();
            Panel container = cardsViewport.ContentPanel;
            container.SuspendLayout();
            container.Controls.Clear();
            orderedCards.Clear();
            activeCards.Clear();

            string q = (txtSearch.Text ?? "").Trim().ToLowerInvariant();
            var items = currentVault.Items
                .Where(it => string.IsNullOrEmpty(q) || (it.Name ?? "").ToLower().Contains(q) || (it.Issuer ?? "").ToLower().Contains(q))
                .ToList();

            if (items.Count == 0)
            {
                var lblEmpty = new Label { Text = "Tidak ada akun OTP.\nKlik '\u2630 > Impor...' untuk mulai.", AutoSize = true, ForeColor = Color.FromArgb(100, 116, 139), Font = new Font("Segoe UI", 10.5f), Location = new Point(20, 30) };
                container.Controls.Add(lblEmpty);
                container.ResumeLayout();
                cardsViewport.SetContentHeight(100);
                return;
            }

            int viewW = cardsViewport.ViewportWidth;
            int cardW = Math.Min(390, Math.Max(300, viewW > 0 ? viewW - 24 : 380));
            long now = (long)(DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;

            foreach (var item in items)
            {
                var card = new DoubleBufferedPanel { Size = new Size(cardW, 105), BackColor = Color.FromArgb(24, 28, 42) };
                card.HandleCreated += (s, e) => UIUtils.SetRounded(card, 16);
                card.Resize += (s, e) => UIUtils.SetRounded(card, 16);

                // --- 1. Issuer / App Title Label (Top, non-copyable) ---
                var lblIssuer = new Label
                {
                    Text = string.IsNullOrEmpty(item.Issuer) ? "TOTP" : item.Issuer,
                    ForeColor = Color.FromArgb(148, 163, 184),
                    AutoSize = true,
                    AutoEllipsis = true,
                    MaximumSize = new Size(cardW - 56, 18),
                    Location = new Point(14, 10),
                    Font = new Font("Segoe UI", 8f, FontStyle.Bold)
                };

                // --- 2. Account Name / Username (Copyable on click!) ---
                var lblName = new ClickableLabel
                {
                    Text = item.Name,
                    Font = new Font("Segoe UI", 11, FontStyle.Bold),
                    AutoSize = true,
                    AutoEllipsis = true,
                    MaximumSize = new Size(cardW - 56, 22),
                    Location = new Point(14, 27),
                    ForeColor = Color.White,
                    Cursor = Cursors.Hand
                };
                string accountName = item.Name;

                // Delete button (Top Right)
                var btnDel = new Button
                {
                    Text = "✕",
                    Width = 24,
                    Height = 24,
                    Location = new Point(cardW - 32, 8),
                    BackColor = Color.Transparent,
                    FlatStyle = FlatStyle.Flat,
                    ForeColor = Color.FromArgb(148, 163, 184),
                    Cursor = Cursors.Hand,
                    Font = new Font("Segoe UI", 8, FontStyle.Bold)
                };
                btnDel.FlatAppearance.BorderSize = 0;
                btnDel.Click += (s, e) => DeleteItem(item);

                // --- 3. OTP Code (Large, Futuristic Neon Cyan) ---
                string secret = Crypto.DecryptWithKey(item.EncryptedSecret, item.Iv, derivedKey);
                string code = Totp.Generate(secret, item.Digits, item.Period, item.Algorithm);
                string fmt = code != "ERROR" && code.Length >= 6 ? code.Substring(0, code.Length / 2) + " " + code.Substring(code.Length / 2) : code;

                var lblCode = new ClickableLabel
                {
                    Text = fmt,
                    Font = new Font("Consolas", 18, FontStyle.Bold),
                    ForeColor = Color.FromArgb(56, 189, 248),
                    AutoSize = true,
                    Location = new Point(14, 57),
                    Cursor = Cursors.Hand
                };

                // --- 3. Pill Copy Button ---
                var btnCopy = new Button
                {
                    Text = "📋 Salin",
                    Width = 80,
                    Height = 32,
                    Location = new Point(cardW - 90, 54),
                    BackColor = Color.FromArgb(37, 99, 235),
                    FlatStyle = FlatStyle.Flat,
                    ForeColor = Color.White,
                    Font = new Font("Segoe UI", 9, FontStyle.Bold),
                    Cursor = Cursors.Hand
                };
                btnCopy.FlatAppearance.BorderSize = 0;
                btnCopy.HandleCreated += (s, e) => UIUtils.SetRounded(btnCopy, 12);

                // --- 4. Countdown Timer & Bar ---
                int rem = item.Period - (int)(now % item.Period);
                var pbar = new ProgressBar
                {
                    Width = 65,
                    Height = 5,
                    Maximum = item.Period,
                    Value = rem,
                    Location = new Point(cardW - 165, 68)
                };
                var lblTimer = new Label
                {
                    Text = rem + "s",
                    ForeColor = rem <= 5 ? Color.FromArgb(248, 113, 113) : Color.FromArgb(148, 163, 184),
                    AutoSize = true,
                    Location = new Point(cardW - 160, 52),
                    Font = new Font("Segoe UI", 8)
                };

                card.Controls.AddRange(new Control[] { lblName, lblIssuer, btnDel, lblCode, btnCopy, pbar, lblTimer });
                container.Controls.Add(card);

                var cardWidgets = new CardWidgets
                {
                    Card = card,
                    Item = item,
                    LblIssuer = lblIssuer,
                    LblName = lblName,
                    LblCode = lblCode,
                    LblTimer = lblTimer,
                    Pbar = pbar,
                    BtnCopy = btnCopy,
                    BtnDel = btnDel,
                    CurrentCode = code,
                    CurrentStep = now / item.Period
                };
                orderedCards.Add(cardWidgets);
                activeCards[item.Id] = cardWidgets;

                lblName.Click += (s, e) => CopyName(cardWidgets, accountName);
                btnCopy.Click += (s, e) => CopyCode(cardWidgets);
                lblCode.Click += (s, e) => CopyCode(cardWidgets);
            }

            container.ResumeLayout();
            AdjustCardWidths();
        }

        private static void CopyToClipboardFast(string text)
        {
            try { Clipboard.SetDataObject(text, true, 3, 25); }
            catch { try { Clipboard.SetText(text); } catch { } }
        }

        private void CopyName(CardWidgets cw, string accountName)
        {
            cw.LblName.Text = "✓ " + accountName;
            cw.LblName.ForeColor = Color.FromArgb(52, 211, 153);
            cw.LblName.Refresh();

            CopyToClipboardFast(accountName);

            if (cw.NameTimer == null)
            {
                cw.NameTimer = new System.Windows.Forms.Timer { Interval = 1200 };
                cw.NameTimer.Tick += (s, e) =>
                {
                    cw.NameTimer.Stop();
                    if (!cw.LblName.IsDisposed)
                    {
                        cw.LblName.Text = accountName;
                        cw.LblName.ForeColor = Color.White;
                    }
                };
            }
            cw.NameTimer.Stop();
            cw.NameTimer.Start();
        }

        private void CopyCode(CardWidgets cw)
        {
            string code = cw.CurrentCode;
            if (string.IsNullOrEmpty(code) || code == "ERROR") return;

            cw.BtnCopy.Text = "✓ Tersalin";
            cw.BtnCopy.BackColor = Color.FromArgb(22, 163, 74);
            cw.BtnCopy.Refresh();

            CopyToClipboardFast(code);

            if (cw.CopyTimer == null)
            {
                cw.CopyTimer = new System.Windows.Forms.Timer { Interval = 1500 };
                cw.CopyTimer.Tick += (s, e) =>
                {
                    cw.CopyTimer.Stop();
                    if (!cw.BtnCopy.IsDisposed)
                    {
                        cw.BtnCopy.Text = "📋 Salin";
                        cw.BtnCopy.BackColor = Color.FromArgb(37, 99, 235);
                    }
                };
            }
            cw.CopyTimer.Stop();
            cw.CopyTimer.Start();

            // Auto-clear clipboard after 30s
            var clearThread = new Thread(() =>
            {
                Thread.Sleep(30000);
                try
                {
                    if (!this.IsDisposed && this.IsHandleCreated)
                    {
                        this.Invoke((Action)(() =>
                        {
                            try { if (Clipboard.GetText() == code) Clipboard.Clear(); } catch { }
                        }));
                    }
                }
                catch { }
            });
            clearThread.IsBackground = true;
            clearThread.Start();
        }

        private void DeleteItem(OtpItem item)
        {
            if (MessageBox.Show("Hapus akun '" + item.Name + "'?", "Hapus OTP", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                currentVault.Items.RemoveAll(i => i.Id == item.Id);
                Storage.Save(currentVault);
                RenderCards();
            }
        }

        internal class ParsedOtpAuthUri
        {
            public string AccountName;
            public string Issuer;
            public string Secret;
            public int Digits;
            public int Period;
            public string Algorithm;
        }

        private static bool TryParseOtpAuthUri(string rawUri, out ParsedOtpAuthUri parsed, out string error)
        {
            parsed = null;
            error = null;

            string trimmed = (rawUri ?? "").Trim();
            if (!trimmed.StartsWith("otpauth://", StringComparison.OrdinalIgnoreCase))
                return false;

            try
            {
                var uri = new Uri(trimmed);
                string type = (uri.Host ?? "").ToLowerInvariant();
                if (type != "totp")
                {
                    error = "Tipe '" + (string.IsNullOrEmpty(type) ? "unknown" : type) + "' tidak didukung (hanya totp).";
                    return false;
                }

                var query = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                string q = uri.Query.TrimStart('?');
                foreach (var part in q.Split(new[] { '&' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    var kv = part.Split(new[] { '=' }, 2);
                    string k = Uri.UnescapeDataString(kv[0].Replace("+", " "));
                    string v = kv.Length == 2 ? Uri.UnescapeDataString(kv[1].Replace("+", " ")) : "";
                    query[k] = v;
                }

                string sec = query.ContainsKey("secret") ? query["secret"].Trim() : "";
                if (string.IsNullOrEmpty(sec))
                {
                    error = "URI tidak memiliki parameter secret.";
                    return false;
                }

                string rawLabel = Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/'));
                string labelIssuer = "";
                string accountName = rawLabel.Trim();
                int colonIdx = rawLabel.IndexOf(':');
                if (colonIdx >= 0)
                {
                    labelIssuer = rawLabel.Substring(0, colonIdx).Trim();
                    accountName = rawLabel.Substring(colonIdx + 1).Trim();
                }

                string queryIssuer = query.ContainsKey("issuer") ? query["issuer"].Trim() : "";
                string issuer = !string.IsNullOrEmpty(queryIssuer) ? queryIssuer : labelIssuer;
                if (string.IsNullOrEmpty(accountName) && !string.IsNullOrEmpty(issuer))
                    accountName = issuer;

                int digits = 6;
                string digRaw;
                if (query.TryGetValue("digits", out digRaw) && !string.IsNullOrEmpty(digRaw))
                {
                    if (!int.TryParse(digRaw.Trim(), out digits) || (digits != 6 && digits != 8))
                    {
                        error = "Digits '" + digRaw + "' tidak didukung (hanya 6 atau 8).";
                        return false;
                    }
                }

                int period = 30;
                string perRaw;
                if (query.TryGetValue("period", out perRaw) && !string.IsNullOrEmpty(perRaw))
                {
                    if (!int.TryParse(perRaw.Trim(), out period) || (period != 30 && period != 60 && period != 90))
                    {
                        error = "Period '" + perRaw + "' tidak didukung (hanya 30, 60, 90).";
                        return false;
                    }
                }

                string alg = "SHA1";
                string algRaw;
                if (query.TryGetValue("algorithm", out algRaw) && !string.IsNullOrEmpty(algRaw))
                {
                    string normAlg = algRaw.Trim().ToUpperInvariant().Replace("-", "");
                    if (normAlg != "SHA1" && normAlg != "SHA256" && normAlg != "SHA512")
                    {
                        error = "Algoritma '" + algRaw + "' tidak didukung (hanya SHA1, SHA256, SHA512).";
                        return false;
                    }
                    alg = normAlg;
                }

                parsed = new ParsedOtpAuthUri
                {
                    AccountName = accountName,
                    Issuer = issuer,
                    Secret = sec,
                    Digits = digits,
                    Period = period,
                    Algorithm = alg
                };
                return true;
            }
            catch
            {
                error = "Format otpauth:// URI tidak valid.";
                return false;
            }
        }

        private static string FormatImportStatusMessage(int importedCount, int dupCount, int skippedCount, int failedCount, string firstErr, out Color statusColor)
        {
            var summary = new List<string>();
            summary.Add("Diimpor: " + importedCount);
            if (dupCount > 0) summary.Add("Duplikat: " + dupCount);
            if (skippedCount > 0) summary.Add("[SKIP]: " + skippedCount);
            if (failedCount > 0) summary.Add("Gagal: " + failedCount);

            string msg = string.Join(" | ", summary.ToArray());
            if (firstErr != null) msg += "\n" + firstErr;

            if (importedCount > 0 && failedCount == 0)
                statusColor = Color.FromArgb(52, 211, 153);
            else if (importedCount > 0 || dupCount > 0)
                statusColor = Color.FromArgb(251, 191, 36);
            else
                statusColor = Color.FromArgb(248, 113, 113);

            return msg;
        }

        private string ProcessUriTextImport(string rawText, bool skipDup, out Color statusColor, out bool clearInput)
        {
            clearInput = false;
            if (derivedKey == null || currentVault == null)
            {
                statusColor = Color.FromArgb(248, 113, 113);
                return "Sesi vault terkunci.";
            }

            var parsedList = new List<ParsedOtpAuthUri>();
            int skippedCount = 0;
            int failedCount = 0;
            int recognizedLines = 0;
            string firstErr = null;

            string[] lines = (rawText ?? "").Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0) continue;

                if (line.StartsWith("[SKIP]", StringComparison.OrdinalIgnoreCase))
                {
                    skippedCount++;
                    continue;
                }

                if (!line.StartsWith("otpauth://", StringComparison.OrdinalIgnoreCase) &&
                    !line.StartsWith("otpauth-migration://", StringComparison.OrdinalIgnoreCase))
                    continue;

                recognizedLines++;
                OtpExport.MigrationBatchResult batchRes;
                int added;
                string err;
                if (TryCollectParsedFromUri(line, parsedList, out batchRes, out added, out err))
                {
                    if (batchRes != null)
                        skippedCount += batchRes.SkippedHotp + batchRes.SkippedUnsupportedAlg;
                }
                else
                {
                    failedCount++;
                    if (firstErr == null) firstErr = err ?? "Format URI tidak valid.";
                }
            }

            if (recognizedLines == 0 && skippedCount == 0)
            {
                statusColor = Color.FromArgb(248, 113, 113);
                return "Tidak ada baris otpauth URI yang ditemukan.";
            }

            int importedCount, dupCount, itemFailCount;
            string itemErr;
            ImportParsedItems(parsedList, skipDup, out importedCount, out dupCount, out itemFailCount, out itemErr);
            failedCount += itemFailCount;
            if (firstErr == null) firstErr = itemErr;

            clearInput = importedCount > 0 && failedCount == 0;
            return FormatImportStatusMessage(importedCount, dupCount, skippedCount, failedCount, firstErr, out statusColor);
        }

        private static string GetParsedSignature(string issuer, string accountName, string cleanedSecret)
        {
            string iss = (issuer ?? "").Trim().ToLowerInvariant();
            string acc = (accountName ?? "").Trim().ToLowerInvariant();
            string sec = (cleanedSecret ?? "").TrimEnd('=');
            return iss + "|" + acc + "|" + sec;
        }

        private static bool TryCollectParsedFromUri(string rawUri, List<ParsedOtpAuthUri> dest, out OtpExport.MigrationBatchResult batchResult, out int addedCount, out string error)
        {
            batchResult = null;
            addedCount = 0;
            error = null;
            string line = (rawUri ?? "").Trim();

            if (line.StartsWith("otpauth://", StringComparison.OrdinalIgnoreCase))
            {
                ParsedOtpAuthUri parsed;
                if (!TryParseOtpAuthUri(line, out parsed, out error)) return false;
                dest.Add(parsed);
                addedCount = 1;
                return true;
            }

            if (line.StartsWith("otpauth-migration://", StringComparison.OrdinalIgnoreCase))
            {
                if (!OtpExport.TryDecodeMigrationUri(line, out batchResult, out error)) return false;
                if (batchResult.Items != null)
                {
                    for (int i = 0; i < batchResult.Items.Count; i++)
                    {
                        dest.Add(batchResult.Items[i]);
                        addedCount++;
                    }
                }
                if (addedCount == 0 && batchResult.SkippedHotp == 0 && batchResult.SkippedUnsupportedAlg == 0)
                {
                    error = "QR Google migration tidak berisi akun TOTP.";
                    return false;
                }
                return true;
            }

            error = "Bukan QR/URI otpauth:// atau otpauth-migration://.";
            return false;
        }

        private void ImportParsedItems(IList<ParsedOtpAuthUri> items, bool skipDuplicates, out int importedCount, out int dupCount, out int failedCount, out string firstErr)
        {
            importedCount = 0;
            dupCount = 0;
            failedCount = 0;
            firstErr = null;

            if (derivedKey == null || currentVault == null)
            {
                firstErr = "Sesi vault terkunci.";
                return;
            }

            var existingKeys = new HashSet<string>(StringComparer.Ordinal);
            if (skipDuplicates)
            {
                foreach (var it in currentVault.Items)
                {
                    try
                    {
                        string sec = Crypto.DecryptWithKey(it.EncryptedSecret, it.Iv, derivedKey);
                        string cleaned = Totp.CleanSecret(sec);
                        existingKeys.Add(GetParsedSignature(it.Issuer, it.Name, cleaned));
                    }
                    catch { }
                }
            }

            if (items != null)
            {
                for (int i = 0; i < items.Count; i++)
                {
                    ParsedOtpAuthUri parsed = items[i];
                    if (parsed == null) continue;

                    string cleanedSec;
                    try
                    {
                        cleanedSec = Totp.CleanSecret(parsed.Secret);
                        Totp.Base32Decode(cleanedSec);
                    }
                    catch (Exception ex)
                    {
                        failedCount++;
                        if (firstErr == null) firstErr = ex.Message;
                        continue;
                    }

                    string iss = (parsed.Issuer ?? "").Trim();
                    string accName = !string.IsNullOrWhiteSpace(parsed.AccountName)
                        ? parsed.AccountName.Trim()
                        : (!string.IsNullOrWhiteSpace(iss) ? iss : "Akun OTP");
                    string sigNew = GetParsedSignature(iss, accName, cleanedSec);

                    if (skipDuplicates && existingKeys.Contains(sigNew))
                    {
                        dupCount++;
                        continue;
                    }

                    string enc, iv;
                    Crypto.EncryptWithKey(cleanedSec, derivedKey, out enc, out iv);

                    currentVault.Items.Add(new OtpItem
                    {
                        Id = "otp_" + Guid.NewGuid().ToString("N"),
                        Name = accName,
                        Issuer = iss,
                        EncryptedSecret = enc,
                        Iv = iv,
                        Digits = parsed.Digits,
                        Period = parsed.Period,
                        Algorithm = (parsed.Algorithm ?? "sha1").ToLowerInvariant()
                    });
                    existingKeys.Add(sigNew);
                    importedCount++;
                }
            }

            if (importedCount > 0)
            {
                Storage.Save(currentVault);
                RenderCards();
            }
        }

        private static string DecodeQrFromImageFile(string filePath)
        {
            byte[] imgBytes = File.ReadAllBytes(filePath);
            using (var ms = new MemoryStream(imgBytes))
            using (var rawImg = Image.FromStream(ms))
            using (var normBmp = new Bitmap(rawImg.Width, rawImg.Height, PixelFormat.Format24bppRgb))
            {
                using (var g = Graphics.FromImage(normBmp))
                {
                    g.Clear(Color.White);
                    g.DrawImage(rawImg, 0, 0, rawImg.Width, rawImg.Height);
                }
                return QrDecoder.DecodeQrText(normBmp);
            }
        }

        private void OpenUnifiedImportDialog()
        {
            const int MODE_MANUAL = 0;
            const int MODE_URI = 1;
            const int MODE_QR = 2;

            List<CameraDevice> devices = NativeCamera.GetDevices();
            using (var camera = new NativeCamera())
            using (var dlg = new Form
            {
                Text = "Impor Vault",
                ClientSize = new Size(430, 588),
                StartPosition = FormStartPosition.CenterParent,
                BackColor = Color.FromArgb(20, 23, 34),
                ForeColor = Color.White,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false
            })
            {
                var lblMode = new Label { Text = "Sumber Impor:", Location = new Point(20, 14), AutoSize = true, ForeColor = Color.FromArgb(148, 163, 184) };
                var cmbMode = new DarkComboBox
                {
                    Width = 390,
                    Location = new Point(20, 34),
                    Font = new Font("Segoe UI", 9f)
                };
                cmbMode.Items.Add("Tambah Manual / 1 URI");
                cmbMode.Items.Add("Daftar URI (otpauth:// / migration / .txt)");
                cmbMode.Items.Add("Pindai QR (Kamera / Upload)");
                cmbMode.SelectedIndex = MODE_MANUAL;

                // Panel 1: Tambah Manual / 1 URI
                var pnlManual = new Panel { Location = new Point(20, 66), Size = new Size(390, 392), BackColor = Color.Transparent };
                var lblUri = new Label { Text = "otpauth:// URI (Auto-fill):", Location = new Point(0, 2), AutoSize = true, ForeColor = Color.FromArgb(148, 163, 184) };
                var txtUri = new TextBox { Width = 390, Location = new Point(0, 22), BackColor = Color.FromArgb(28, 32, 48), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
                var lblName = new Label { Text = "Nama Akun *:", Location = new Point(0, 56), AutoSize = true, ForeColor = Color.White };
                var txtName = new TextBox { Width = 390, Location = new Point(0, 76), BackColor = Color.FromArgb(28, 32, 48), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
                var lblSec = new Label { Text = "Secret Key (Base32) *:", Location = new Point(0, 110), AutoSize = true, ForeColor = Color.White };
                var txtSec = new TextBox { Width = 390, Location = new Point(0, 130), BackColor = Color.FromArgb(28, 32, 48), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
                var lblIss = new Label { Text = "Issuer (Opsional):", Location = new Point(0, 164), AutoSize = true, ForeColor = Color.FromArgb(148, 163, 184) };
                var txtIss = new TextBox { Width = 390, Location = new Point(0, 184), BackColor = Color.FromArgb(28, 32, 48), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle };

                var lblDig = new Label { Text = "Digits:", Location = new Point(0, 222), AutoSize = true, ForeColor = Color.FromArgb(148, 163, 184) };
                var cmbDig = new DarkComboBox { Width = 118, Location = new Point(0, 242), Font = new Font("Segoe UI", 9f) };
                cmbDig.Items.AddRange(new object[] { "6", "8" });
                cmbDig.SelectedIndex = 0;

                var lblPer = new Label { Text = "Period (detik):", Location = new Point(134, 222), AutoSize = true, ForeColor = Color.FromArgb(148, 163, 184) };
                var cmbPer = new DarkComboBox { Width = 118, Location = new Point(134, 242), Font = new Font("Segoe UI", 9f) };
                cmbPer.Items.AddRange(new object[] { "30", "60", "90" });
                cmbPer.SelectedIndex = 0;

                var lblAlg = new Label { Text = "Algoritma:", Location = new Point(268, 222), AutoSize = true, ForeColor = Color.FromArgb(148, 163, 184) };
                var cmbAlg = new DarkComboBox { Width = 122, Location = new Point(268, 242), Font = new Font("Segoe UI", 9f) };
                cmbAlg.Items.AddRange(new object[] { "SHA-1", "SHA-256", "SHA-512" });
                cmbAlg.SelectedIndex = 0;
                pnlManual.Controls.AddRange(new Control[] { lblUri, txtUri, lblName, txtName, lblSec, txtSec, lblIss, txtIss, lblDig, cmbDig, lblPer, cmbPer, lblAlg, cmbAlg });

                // Panel 2: Daftar URI Massal
                var pnlUri = new Panel { Location = new Point(20, 66), Size = new Size(390, 392), BackColor = Color.Transparent, Visible = false };
                var lblUriSub = new Label
                {
                    Text = "Tempel otpauth URI per baris (hasil decryptor.bat):",
                    Location = new Point(0, 2),
                    AutoSize = true,
                    ForeColor = Color.FromArgb(148, 163, 184),
                    Font = new Font("Segoe UI", 8.5f)
                };
                var txtUris = new TextBox
                {
                    Location = new Point(0, 24),
                    Size = new Size(390, 324),
                    Multiline = true,
                    AcceptsReturn = true,
                    ScrollBars = ScrollBars.Vertical,
                    WordWrap = true,
                    MaxLength = 0,
                    BackColor = Color.FromArgb(28, 32, 48),
                    ForeColor = Color.White,
                    BorderStyle = BorderStyle.FixedSingle,
                    Font = new Font("Consolas", 8.5f)
                };
                var btnLoadFile = new Button { Text = "Buka .txt...", Width = 110, Height = 28, Location = new Point(280, 356), BackColor = Color.FromArgb(38, 43, 63), FlatStyle = FlatStyle.Flat, ForeColor = Color.White, Font = new Font("Segoe UI", 8.5f), Cursor = Cursors.Hand };
                btnLoadFile.FlatAppearance.BorderSize = 0;
                btnLoadFile.HandleCreated += (s, e) => UIUtils.SetRounded(btnLoadFile, 10);
                pnlUri.Controls.AddRange(new Control[] { lblUriSub, txtUris, btnLoadFile });

                // Panel 2: Pindai QR (Webcam + Gambar)
                var pnlQr = new Panel { Location = new Point(20, 66), Size = new Size(390, 392), BackColor = Color.Transparent, Visible = false };
                var cmbCam = new DarkComboBox
                {
                    Location = new Point(0, 0),
                    Width = 272,
                    Font = new Font("Segoe UI", 9f)
                };
                if (devices.Count > 0)
                {
                    for (int i = 0; i < devices.Count; i++) cmbCam.Items.Add(devices[i]);
                    cmbCam.SelectedIndex = 0;
                }
                else
                {
                    cmbCam.Items.Add("(Tidak ada kamera terdeteksi)");
                    cmbCam.SelectedIndex = 0;
                    cmbCam.Enabled = false;
                }

                var btnCamToggle = new Button
                {
                    Text = "Mulai Kamera",
                    Width = 110,
                    Height = 27,
                    Location = new Point(280, 0),
                    BackColor = Color.FromArgb(38, 43, 63),
                    FlatStyle = FlatStyle.Flat,
                    ForeColor = Color.White,
                    Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                    Cursor = Cursors.Hand,
                    Enabled = devices.Count > 0
                };
                btnCamToggle.FlatAppearance.BorderSize = 0;
                btnCamToggle.HandleCreated += (s, e) => UIUtils.SetRounded(btnCamToggle, 10);

                bool flashSuccess = false;
                var picPreview = new PictureBox
                {
                    Location = new Point(0, 34),
                    Size = new Size(390, 210),
                    BackColor = Color.FromArgb(14, 16, 25),
                    SizeMode = PictureBoxSizeMode.Zoom
                };

                var btnLoadImage = new Button
                {
                    Text = "Upload QR...",
                    Width = 136,
                    Height = 28,
                    Location = new Point(0, 252),
                    BackColor = Color.FromArgb(38, 43, 63),
                    FlatStyle = FlatStyle.Flat,
                    ForeColor = Color.White,
                    Font = new Font("Segoe UI", 8.5f),
                    Cursor = Cursors.Hand
                };
                btnLoadImage.FlatAppearance.BorderSize = 0;
                btnLoadImage.HandleCreated += (s, e) => UIUtils.SetRounded(btnLoadImage, 10);

                var btnClearQueue = new Button
                {
                    Text = "Bersihkan",
                    Width = 84,
                    Height = 28,
                    Location = new Point(144, 252),
                    BackColor = Color.FromArgb(38, 43, 63),
                    FlatStyle = FlatStyle.Flat,
                    ForeColor = Color.FromArgb(203, 213, 225),
                    Font = new Font("Segoe UI", 8.5f),
                    Cursor = Cursors.Hand,
                    Enabled = false
                };
                btnClearQueue.FlatAppearance.BorderSize = 0;
                btnClearQueue.HandleCreated += (s, e) => UIUtils.SetRounded(btnClearQueue, 10);

                var lblQueueHint = new Label
                {
                    Text = "Antrean QR siap simpan:",
                    Location = new Point(238, 258),
                    AutoSize = true,
                    ForeColor = Color.FromArgb(148, 163, 184),
                    Font = new Font("Segoe UI", 8f)
                };

                var txtQueue = new TextBox
                {
                    Location = new Point(0, 288),
                    Size = new Size(390, 102),
                    Multiline = true,
                    ReadOnly = true,
                    ScrollBars = ScrollBars.Vertical,
                    WordWrap = false,
                    BackColor = Color.FromArgb(28, 32, 48),
                    ForeColor = Color.FromArgb(203, 213, 225),
                    BorderStyle = BorderStyle.FixedSingle,
                    Font = new Font("Consolas", 8.5f),
                    Text = "(Belum ada QR terdeteksi. Arahkan QR atau pilih gambar.)"
                };
                pnlQr.Controls.AddRange(new Control[] { cmbCam, btnCamToggle, picPreview, btnLoadImage, btnClearQueue, lblQueueHint, txtQueue });

                // Footer bersama
                var chkSkipDup = new CheckBox
                {
                    Text = "Lewati duplikat",
                    Checked = true,
                    AutoSize = true,
                    Location = new Point(20, 464),
                    ForeColor = Color.FromArgb(203, 213, 225),
                    Font = new Font("Segoe UI", 8.5f),
                    Cursor = Cursors.Hand
                };
                var lblStatus = new Label
                {
                    Location = new Point(20, 488),
                    Size = new Size(390, 42),
                    ForeColor = Color.FromArgb(148, 163, 184),
                    Font = new Font("Segoe UI", 8.5f),
                    Text = "Isi manual atau tempel 1 URI otpauth://."
                };

                var btnCancel = new Button { Text = "Tutup", Width = 188, Height = 38, Location = new Point(20, 536), BackColor = Color.FromArgb(38, 43, 63), FlatStyle = FlatStyle.Flat, ForeColor = Color.White, Font = new Font("Segoe UI", 9, FontStyle.Bold), Cursor = Cursors.Hand };
                btnCancel.FlatAppearance.BorderSize = 0;
                btnCancel.HandleCreated += (s, e) => UIUtils.SetRounded(btnCancel, 12);

                var btnAction = new Button { Text = "Simpan Akun", Width = 188, Height = 38, Location = new Point(222, 536), BackColor = Color.FromArgb(37, 99, 235), FlatStyle = FlatStyle.Flat, ForeColor = Color.White, Font = new Font("Segoe UI", 9, FontStyle.Bold), Cursor = Cursors.Hand };
                btnAction.FlatAppearance.BorderSize = 0;
                btnAction.HandleCreated += (s, e) => UIUtils.SetRounded(btnAction, 12);

                txtUri.TextChanged += (s, e) =>
                {
                    string raw = txtUri.Text.Trim();
                    if (!raw.StartsWith("otpauth://", StringComparison.OrdinalIgnoreCase))
                    {
                        if (cmbMode.SelectedIndex == MODE_MANUAL)
                        {
                            lblStatus.ForeColor = Color.FromArgb(148, 163, 184);
                            lblStatus.Text = "Isi manual atau tempel 1 URI otpauth://.";
                        }
                        return;
                    }

                    ParsedOtpAuthUri parsed;
                    string err;
                    if (TryParseOtpAuthUri(raw, out parsed, out err))
                    {
                        txtName.Text = parsed.AccountName;
                        txtSec.Text = parsed.Secret;
                        txtIss.Text = parsed.Issuer;
                        cmbDig.SelectedIndex = parsed.Digits == 8 ? 1 : 0;
                        cmbPer.SelectedIndex = parsed.Period == 90 ? 2 : (parsed.Period == 60 ? 1 : 0);
                        cmbAlg.SelectedIndex = parsed.Algorithm == "SHA512" ? 2 : (parsed.Algorithm == "SHA256" ? 1 : 0);
                        lblStatus.ForeColor = Color.FromArgb(52, 211, 153);
                        lblStatus.Text = "URI valid terbaca. Klik Simpan Akun.";
                    }
                    else
                    {
                        lblStatus.ForeColor = Color.FromArgb(248, 113, 113);
                        lblStatus.Text = err ?? "Format otpauth:// URI tidak valid.";
                    }
                };

                var queuedItems = new List<ParsedOtpAuthUri>();
                var queuedKeys = new HashSet<string>(StringComparer.Ordinal);
                var scannedPayloads = new HashSet<string>(StringComparer.Ordinal);
                long lastSeq = 0;
                DateTime lastDecodeAt = DateTime.MinValue;
                int decodingFlag = 0;
                bool dialogClosing = false;

                var previewTimer = new System.Windows.Forms.Timer { Interval = 45 };
                var flashTimer = new System.Windows.Forms.Timer { Interval = 650 };
                flashTimer.Tick += (s, e) =>
                {
                    flashTimer.Stop();
                    flashSuccess = false;
                    picPreview.Invalidate();
                };

                picPreview.Paint += (s, e) =>
                {
                    if (picPreview.Image == null)
                    {
                        using (var br = new SolidBrush(Color.FromArgb(148, 163, 184)))
                        using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                        using (var phFont = new Font("Segoe UI", 9f))
                        {
                            string ph = camera.IsRunning
                                ? "Menunggu frame kamera..."
                                : "Kamera tidak aktif.\nPilih kamera atau 'Upload QR...'.";
                            e.Graphics.DrawString(ph, phFont, br, new RectangleF(10, 10, picPreview.Width - 20, picPreview.Height - 20), sf);
                        }
                    }

                    Color borderCol = flashSuccess
                        ? Color.FromArgb(16, 185, 129)
                        : (camera.IsRunning ? Color.FromArgb(59, 130, 246) : Color.FromArgb(43, 49, 74));
                    using (var pen = new Pen(borderCol, flashSuccess ? 3f : 1.5f))
                        e.Graphics.DrawRectangle(pen, 1, 1, picPreview.Width - 3, picPreview.Height - 3);
                };

                Action syncActionButton = () =>
                {
                    int mode = cmbMode.SelectedIndex;
                    if (mode == MODE_MANUAL)
                    {
                        btnAction.Text = "Simpan Akun";
                        btnAction.Enabled = true;
                        dlg.AcceptButton = btnAction;
                    }
                    else if (mode == MODE_URI)
                    {
                        btnAction.Text = "Impor URI";
                        btnAction.Enabled = true;
                        dlg.AcceptButton = null;
                    }
                    else
                    {
                        btnAction.Text = "Simpan (" + queuedItems.Count + " Akun)";
                        btnAction.Enabled = queuedItems.Count > 0;
                        dlg.AcceptButton = null;
                    }
                };

                Action refreshQueueUi = () =>
                {
                    if (queuedItems.Count == 0)
                    {
                        txtQueue.Text = "(Belum ada QR terdeteksi. Arahkan QR atau pilih gambar.)";
                        btnClearQueue.Enabled = false;
                    }
                    else
                    {
                        var sb = new StringBuilder();
                        for (int i = 0; i < queuedItems.Count; i++)
                        {
                            ParsedOtpAuthUri it = queuedItems[i];
                            string title = !string.IsNullOrEmpty(it.Issuer)
                                ? (it.Issuer + " - " + it.AccountName)
                                : it.AccountName;
                            sb.AppendLine((i + 1) + ". " + title + " [" + it.Algorithm + ", " + it.Digits + "d]");
                        }
                        txtQueue.Text = sb.ToString();
                        btnClearQueue.Enabled = true;
                    }
                    syncActionButton();
                };

                Action<string, string> processDecodedPayload = (rawQr, sourceLabel) =>
                {
                    string trimmedQr = (rawQr ?? "").Trim();
                    if (string.IsNullOrEmpty(trimmedQr)) return;

                    if (scannedPayloads.Contains(trimmedQr))
                    {
                        lblStatus.ForeColor = Color.FromArgb(251, 191, 36);
                        lblStatus.Text = "QR dari " + sourceLabel + " sudah ada dalam antrean (" + queuedItems.Count + " akun).";
                        return;
                    }

                    var temp = new List<ParsedOtpAuthUri>();
                    OtpExport.MigrationBatchResult batchRes;
                    int foundCount;
                    string err;
                    if (!TryCollectParsedFromUri(trimmedQr, temp, out batchRes, out foundCount, out err))
                    {
                        lblStatus.ForeColor = Color.FromArgb(248, 113, 113);
                        lblStatus.Text = err ?? "QR terbaca bukan URI OTP yang didukung.";
                        return;
                    }

                    scannedPayloads.Add(trimmedQr);
                    int newlyAdded = 0;
                    for (int i = 0; i < temp.Count; i++)
                    {
                        ParsedOtpAuthUri p = temp[i];
                        string cleanedSec = p.Secret;
                        try { cleanedSec = Totp.CleanSecret(p.Secret); } catch { }
                        string sig = GetParsedSignature(p.Issuer, p.AccountName, cleanedSec);
                        if (queuedKeys.Contains(sig)) continue;
                        queuedKeys.Add(sig);
                        queuedItems.Add(p);
                        newlyAdded++;
                    }

                    refreshQueueUi();
                    flashSuccess = true;
                    picPreview.Invalidate();
                    flashTimer.Stop();
                    flashTimer.Start();

                    string batchHint = "";
                    if (batchRes != null && batchRes.BatchSize > 1)
                        batchHint = " [Batch " + (batchRes.BatchIndex + 1) + "/" + batchRes.BatchSize + "]";

                    lblStatus.ForeColor = Color.FromArgb(52, 211, 153);
                    lblStatus.Text = "Terdeteksi " + foundCount + " akun" + batchHint + " (+" + newlyAdded + " baru). Klik Simpan atau pindai QR lain.";
                };

                Action stopCameraUi = () =>
                {
                    previewTimer.Stop();
                    camera.Stop();
                    Image old = picPreview.Image;
                    picPreview.Image = null;
                    if (old != null) old.Dispose();
                    btnCamToggle.Text = "Mulai Kamera";
                    picPreview.Invalidate();
                };

                Action startSelectedCamera = () =>
                {
                    if (devices.Count == 0 || cmbCam.SelectedIndex < 0) return;
                    try
                    {
                        lastSeq = 0;
                        camera.Start(cmbCam.SelectedIndex);
                        previewTimer.Start();
                        btnCamToggle.Text = "Stop Kamera";
                        lblStatus.ForeColor = Color.FromArgb(148, 163, 184);
                        lblStatus.Text = "Arahkan QR otpauth:// atau Google Export ke kamera...";
                        picPreview.Invalidate();
                    }
                    catch (Exception ex)
                    {
                        stopCameraUi();
                        lblStatus.ForeColor = Color.FromArgb(248, 113, 113);
                        lblStatus.Text = "Kamera gagal dibuka: " + ex.Message + " (Cek izin kamera Windows atau tutup aplikasi lain).";
                    }
                };

                cmbMode.SelectedIndexChanged += (s, e) =>
                {
                    int mode = cmbMode.SelectedIndex;
                    pnlManual.Visible = mode == MODE_MANUAL;
                    pnlUri.Visible = mode == MODE_URI;
                    pnlQr.Visible = mode == MODE_QR;
                    syncActionButton();

                    if (mode != MODE_QR && camera.IsRunning)
                        stopCameraUi();

                    if (mode == MODE_MANUAL)
                    {
                        lblStatus.ForeColor = Color.FromArgb(148, 163, 184);
                        lblStatus.Text = "Isi manual atau tempel 1 URI otpauth://.";
                        txtUri.Focus();
                    }
                    else if (mode == MODE_URI)
                    {
                        lblStatus.ForeColor = Color.FromArgb(148, 163, 184);
                        lblStatus.Text = "Tempel daftar URI atau muat dari file .txt.";
                        txtUris.Focus();
                    }
                    else
                    {
                        if (devices.Count > 0 && !camera.IsRunning)
                            startSelectedCamera();
                        else if (devices.Count == 0)
                        {
                            lblStatus.ForeColor = Color.FromArgb(148, 163, 184);
                            lblStatus.Text = "Kamera tidak ditemukan. Gunakan 'Upload QR...'.";
                        }
                    }
                };

                btnLoadFile.Click += (s, e) =>
                {
                    using (var ofd = new OpenFileDialog
                    {
                        Title = "Pilih file daftar URI (.txt)",
                        Filter = "Text Files (*.txt)|*.txt|All Files (*.*)|*.*"
                    })
                    {
                        if (ofd.ShowDialog(dlg) == DialogResult.OK)
                        {
                            try
                            {
                                txtUris.Text = File.ReadAllText(ofd.FileName, Encoding.UTF8);
                                lblStatus.ForeColor = Color.FromArgb(148, 163, 184);
                                lblStatus.Text = "File dimuat: " + Path.GetFileName(ofd.FileName);
                            }
                            catch (Exception ex)
                            {
                                lblStatus.ForeColor = Color.FromArgb(248, 113, 113);
                                lblStatus.Text = "Gagal membaca file: " + ex.Message;
                            }
                        }
                    }
                };

                previewTimer.Tick += (s, e) =>
                {
                    if (dialogClosing || !camera.IsRunning) return;
                    Bitmap frame = camera.TryGetLatestBitmap(ref lastSeq);
                    if (frame == null) return;

                    Image old = picPreview.Image;
                    picPreview.Image = frame;
                    if (old != null) old.Dispose();

                    if ((DateTime.UtcNow - lastDecodeAt).TotalMilliseconds >= 160 &&
                        Interlocked.CompareExchange(ref decodingFlag, 1, 0) == 0)
                    {
                        lastDecodeAt = DateTime.UtcNow;
                        Bitmap copyForDecode = null;
                        try { copyForDecode = (Bitmap)frame.Clone(); }
                        catch
                        {
                            Interlocked.Exchange(ref decodingFlag, 0);
                            return;
                        }

                        ThreadPool.QueueUserWorkItem(_ =>
                        {
                            string qrText = null;
                            try { qrText = QrDecoder.DecodeQrText(copyForDecode); }
                            catch { }
                            finally
                            {
                                copyForDecode.Dispose();
                                Interlocked.Exchange(ref decodingFlag, 0);
                            }

                            if (!string.IsNullOrEmpty(qrText) && !dialogClosing && !dlg.IsDisposed && dlg.IsHandleCreated)
                            {
                                try
                                {
                                    dlg.BeginInvoke(new Action(() =>
                                    {
                                        if (!dialogClosing && !dlg.IsDisposed && cmbMode.SelectedIndex == MODE_QR)
                                            processDecodedPayload(qrText, "kamera");
                                    }));
                                }
                                catch { }
                            }
                        });
                    }
                };

                btnCamToggle.Click += (s, e) =>
                {
                    if (camera.IsRunning)
                    {
                        stopCameraUi();
                        lblStatus.ForeColor = Color.FromArgb(148, 163, 184);
                        lblStatus.Text = "Kamera dihentikan.";
                    }
                    else
                    {
                        startSelectedCamera();
                    }
                };

                cmbCam.SelectedIndexChanged += (s, e) =>
                {
                    if (camera.IsRunning && cmbMode.SelectedIndex == MODE_QR) startSelectedCamera();
                };

                btnLoadImage.Click += (s, e) =>
                {
                    using (var ofd = new OpenFileDialog
                    {
                        Title = "Pilih file gambar QR Code",
                        Filter = "Image Files (*.png;*.jpg;*.jpeg;*.bmp;*.gif)|*.png;*.jpg;*.jpeg;*.bmp;*.gif|All Files (*.*)|*.*"
                    })
                    {
                        if (ofd.ShowDialog(dlg) != DialogResult.OK) return;
                        try
                        {
                            string qrText = DecodeQrFromImageFile(ofd.FileName);
                            if (string.IsNullOrEmpty(qrText))
                            {
                                lblStatus.ForeColor = Color.FromArgb(248, 113, 113);
                                lblStatus.Text = "QR Code tidak terbaca di gambar: " + Path.GetFileName(ofd.FileName);
                                return;
                            }
                            processDecodedPayload(qrText, Path.GetFileName(ofd.FileName));
                        }
                        catch (Exception ex)
                        {
                            lblStatus.ForeColor = Color.FromArgb(248, 113, 113);
                            lblStatus.Text = "Gagal memindai gambar: " + ex.Message;
                        }
                    }
                };

                btnClearQueue.Click += (s, e) =>
                {
                    queuedItems.Clear();
                    queuedKeys.Clear();
                    scannedPayloads.Clear();
                    refreshQueueUi();
                    lblStatus.ForeColor = Color.FromArgb(148, 163, 184);
                    lblStatus.Text = "Antrean dibersihkan.";
                };

                btnAction.Click += (s, e) =>
                {
                    int mode = cmbMode.SelectedIndex;
                    if (mode == MODE_MANUAL)
                    {
                        string rawUri = txtUri.Text.Trim();
                        if (rawUri.StartsWith("otpauth://", StringComparison.OrdinalIgnoreCase))
                        {
                            ParsedOtpAuthUri parsedUri;
                            string uriErr;
                            if (!TryParseOtpAuthUri(rawUri, out parsedUri, out uriErr))
                            {
                                lblStatus.ForeColor = Color.FromArgb(248, 113, 113);
                                lblStatus.Text = uriErr ?? "Format otpauth:// URI tidak valid.";
                                return;
                            }
                        }

                        if (string.IsNullOrWhiteSpace(txtName.Text))
                        {
                            lblStatus.ForeColor = Color.FromArgb(248, 113, 113);
                            lblStatus.Text = "Nama akun wajib diisi.";
                            return;
                        }

                        var manualItem = new ParsedOtpAuthUri
                        {
                            AccountName = txtName.Text.Trim(),
                            Issuer = txtIss.Text.Trim(),
                            Secret = txtSec.Text,
                            Digits = int.Parse(cmbDig.SelectedItem.ToString()),
                            Period = int.Parse(cmbPer.SelectedItem.ToString()),
                            Algorithm = cmbAlg.SelectedItem.ToString().ToUpperInvariant().Replace("-", "")
                        };

                        int mImp, mDup, mFail;
                        string mErr;
                        ImportParsedItems(new[] { manualItem }, chkSkipDup.Checked, out mImp, out mDup, out mFail, out mErr);
                        if (mImp > 0)
                        {
                            dlg.Close();
                            return;
                        }

                        lblStatus.ForeColor = mDup > 0 ? Color.FromArgb(251, 191, 36) : Color.FromArgb(248, 113, 113);
                        lblStatus.Text = mDup > 0
                            ? "Akun duplikat sudah ada di brankas."
                            : (mErr ?? "Gagal menyimpan akun.");
                        return;
                    }

                    if (mode == MODE_URI)
                    {
                        Color col;
                        bool clear;
                        string msg = ProcessUriTextImport(txtUris.Text, chkSkipDup.Checked, out col, out clear);
                        lblStatus.ForeColor = col;
                        lblStatus.Text = msg;
                        if (clear) txtUris.Clear();
                        return;
                    }

                    int importedCount, dupCount, failCount;
                    string itemErr;
                    ImportParsedItems(queuedItems, chkSkipDup.Checked, out importedCount, out dupCount, out failCount, out itemErr);

                    Color qrCol;
                    lblStatus.Text = FormatImportStatusMessage(importedCount, dupCount, 0, failCount, itemErr, out qrCol);
                    lblStatus.ForeColor = qrCol;
                    if (importedCount > 0 && failCount == 0)
                    {
                        queuedItems.Clear();
                        queuedKeys.Clear();
                        scannedPayloads.Clear();
                        refreshQueueUi();
                    }
                };

                btnCancel.Click += (s, e) => dlg.Close();
                dlg.AcceptButton = btnAction;
                dlg.CancelButton = btnCancel;
                dlg.Shown += (s, e) => txtUri.Focus();
                dlg.FormClosing += (s, e) =>
                {
                    dialogClosing = true;
                    previewTimer.Stop();
                    previewTimer.Dispose();
                    flashTimer.Stop();
                    flashTimer.Dispose();
                    stopCameraUi();
                    txtUri.Clear();
                    txtSec.Clear();
                    txtUris.Clear();
                    queuedItems.Clear();
                    queuedKeys.Clear();
                    scannedPayloads.Clear();
                };

                dlg.Controls.AddRange(new Control[] { lblMode, cmbMode, pnlManual, pnlUri, pnlQr, chkSkipDup, lblStatus, btnCancel, btnAction });
                dlg.ShowDialog(this);
            }
        }

        private sealed class QrSlide
        {
            public string Title;
            public string Uri;
        }

        private bool PromptMasterPassword(out byte[] verifiedPwBytes)
        {
            verifiedPwBytes = null;
            bool ok = false;

            using (var dlg = new Form
            {
                Text = "Verifikasi Password",
                ClientSize = new Size(334, 166),
                StartPosition = FormStartPosition.CenterParent,
                BackColor = Color.FromArgb(20, 23, 34),
                ForeColor = Color.White,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false
            })
            {
                var lblPrompt = new Label
                {
                    Text = "Master Password untuk Ekspor:",
                    Location = new Point(20, 16),
                    AutoSize = true,
                    ForeColor = Color.FromArgb(203, 213, 225)
                };
                var txtPw = new TextBox
                {
                    UseSystemPasswordChar = true,
                    Width = 294,
                    Location = new Point(20, 40),
                    BackColor = Color.FromArgb(28, 32, 48),
                    ForeColor = Color.White,
                    BorderStyle = BorderStyle.FixedSingle
                };
                var lblErr = new Label
                {
                    Location = new Point(20, 70),
                    Size = new Size(294, 32),
                    ForeColor = Color.FromArgb(248, 113, 113),
                    Font = new Font("Segoe UI", 8.5f)
                };

                var btnCancel = new Button { Text = "Batal", Width = 142, Height = 36, Location = new Point(20, 112), BackColor = Color.FromArgb(38, 43, 63), FlatStyle = FlatStyle.Flat, ForeColor = Color.White, Cursor = Cursors.Hand };
                btnCancel.FlatAppearance.BorderSize = 0;
                btnCancel.HandleCreated += (s, e) => UIUtils.SetRounded(btnCancel, 12);

                var btnOk = new Button { Text = "Lanjut", Width = 142, Height = 36, Location = new Point(172, 112), BackColor = Color.FromArgb(37, 99, 235), FlatStyle = FlatStyle.Flat, ForeColor = Color.White, Font = new Font("Segoe UI", 9, FontStyle.Bold), Cursor = Cursors.Hand };
                btnOk.FlatAppearance.BorderSize = 0;
                btnOk.HandleCreated += (s, e) => UIUtils.SetRounded(btnOk, 12);

                byte[] capturedPw = null;
                btnCancel.Click += (s, e) => dlg.Close();
                btnOk.Click += (s, e) =>
                {
                    if (currentVault == null || saltBytes == null || !Crypto.VerifyPassword(txtPw.Text, saltBytes, currentVault.MasterHash))
                    {
                        lblErr.Text = "Master password salah!";
                        txtPw.Clear();
                        txtPw.Focus();
                        return;
                    }
                    capturedPw = Encoding.UTF8.GetBytes(txtPw.Text);
                    txtPw.Clear();
                    ok = true;
                    dlg.Close();
                };

                dlg.AcceptButton = btnOk;
                dlg.CancelButton = btnCancel;
                dlg.Shown += (s, e) => txtPw.Focus();
                dlg.Controls.AddRange(new Control[] { lblPrompt, txtPw, lblErr, btnCancel, btnOk });
                dlg.ShowDialog(this);
                verifiedPwBytes = capturedPw;
            }
            return ok;
        }

        private void OpenExportWithPasswordPrompt()
        {
            byte[] verifiedPwBytes;
            if (!PromptMasterPassword(out verifiedPwBytes))
                return;

            try
            {
                OpenExportDialog(verifiedPwBytes);
            }
            finally
            {
                if (verifiedPwBytes != null)
                    Array.Clear(verifiedPwBytes, 0, verifiedPwBytes.Length);
            }
        }

        private void OpenExportDialog(byte[] verifiedPwBytes)
        {
            if (currentVault == null || currentVault.Items.Count == 0)
            {
                MessageBox.Show("Belum ada akun OTP untuk diekspor.", "Ekspor", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var batchSlides = new List<QrSlide>();
            var singleSlides = new List<QrSlide>();
            var paramPayloads = new List<byte[]>();
            int non30PeriodCount = 0;

            try
            {
                foreach (var item in currentVault.Items)
                {
                    string plain = Crypto.DecryptWithKey(item.EncryptedSecret, item.Iv, derivedKey);
                    if (item.Period != 30) non30PeriodCount++;

                    paramPayloads.Add(OtpExport.EncodeOtpParameters(item, plain));
                    string singleUri = OtpExport.BuildOtpAuthUri(item, plain);
                    string label = string.IsNullOrEmpty(item.Issuer)
                        ? item.Name
                        : item.Issuer + " | " + item.Name;
                    singleSlides.Add(new QrSlide
                    {
                        Title = label + " (" + item.Algorithm.ToUpperInvariant() + ", " + item.Digits + "d, " + item.Period + "s)",
                        Uri = singleUri
                    });
                }

                List<int> batchCounts;
                List<string> migrationUris = OtpExport.BuildMigrationUris(paramPayloads, out batchCounts);
                for (int i = 0; i < migrationUris.Count; i++)
                {
                    batchSlides.Add(new QrSlide
                    {
                        Title = "QR Batch " + (i + 1) + " dari " + migrationUris.Count + " (" + batchCounts[i] + " akun)",
                        Uri = migrationUris[i]
                    });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gagal menyiapkan ekspor: " + ex.Message, "Ekspor", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            finally
            {
                for (int i = 0; i < paramPayloads.Count; i++)
                    Array.Clear(paramPayloads[i], 0, paramPayloads[i].Length);
            }

            using (var dlg = new Form
            {
                Text = "Ekspor Vault",
                ClientSize = new Size(394, 534),
                StartPosition = FormStartPosition.CenterParent,
                BackColor = Color.FromArgb(20, 23, 34),
                ForeColor = Color.White,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false
            })
            {
                var lblMode = new Label { Text = "Format Ekspor:", Location = new Point(20, 14), AutoSize = true, ForeColor = Color.FromArgb(148, 163, 184) };
                var cmbMode = new DarkComboBox { Width = 354, Location = new Point(20, 34), Font = new Font("Segoe UI", 9f) };
                cmbMode.Items.Add("QR Batch (Google Auth / Aegis)");
                cmbMode.Items.Add("QR Per Akun (Aegis / Standar)");
                cmbMode.Items.Add("Encrypted JSON (Aegis / decrypt.py)");
                cmbMode.SelectedIndex = 0;

                var lblWarn = new Label
                {
                    Location = new Point(20, 62),
                    Size = new Size(354, 30),
                    ForeColor = Color.FromArgb(251, 191, 36),
                    Font = new Font("Segoe UI", 8f),
                    Text = ""
                };

                var picQr = new CrispPictureBox
                {
                    Size = new Size(300, 300),
                    Location = new Point((dlg.ClientSize.Width - 300) / 2, 96),
                    BackColor = Color.White,
                    SizeMode = PictureBoxSizeMode.Zoom
                };

                var lblInfo = new Label
                {
                    Location = new Point(20, 404),
                    Size = new Size(354, 34),
                    TextAlign = ContentAlignment.MiddleCenter,
                    ForeColor = Color.FromArgb(203, 213, 225),
                    Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
                };

                var btnPrev = new Button { Text = "< Sebelumnya", Width = 110, Height = 30, Location = new Point(20, 442), BackColor = Color.FromArgb(38, 43, 63), FlatStyle = FlatStyle.Flat, ForeColor = Color.White, Cursor = Cursors.Hand };
                btnPrev.FlatAppearance.BorderSize = 0;
                btnPrev.HandleCreated += (s, e) => UIUtils.SetRounded(btnPrev, 10);

                var lblPage = new Label { Location = new Point(136, 442), Size = new Size(122, 30), TextAlign = ContentAlignment.MiddleCenter, ForeColor = Color.FromArgb(148, 163, 184), Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };

                var btnNext = new Button { Text = "Berikutnya >", Width = 110, Height = 30, Location = new Point(264, 442), BackColor = Color.FromArgb(38, 43, 63), FlatStyle = FlatStyle.Flat, ForeColor = Color.White, Cursor = Cursors.Hand };
                btnNext.FlatAppearance.BorderSize = 0;
                btnNext.HandleCreated += (s, e) => UIUtils.SetRounded(btnNext, 10);

                var pnlJson = new Panel
                {
                    Location = new Point(20, 70),
                    Size = new Size(354, 402),
                    BackColor = Color.FromArgb(24, 28, 42),
                    Visible = false
                };
                pnlJson.HandleCreated += (s, e) => UIUtils.SetRounded(pnlJson, 14);

                var lblJsonTitle = new Label
                {
                    Text = "Ekspor Encrypted JSON (Aegis v1)",
                    Location = new Point(18, 18),
                    Size = new Size(318, 22),
                    ForeColor = Color.White,
                    Font = new Font("Segoe UI", 10.5f, FontStyle.Bold)
                };
                var lblJsonDesc = new Label
                {
                    Text = "Mengekspor " + currentVault.Items.Count + " akun OTP dengan Scrypt (N=32768) + AES-256-GCM.\nKompatibel dengan Aegis, decrypt.py, dan decryptor.bat.",
                    Location = new Point(18, 46),
                    Size = new Size(318, 52),
                    ForeColor = Color.FromArgb(148, 163, 184),
                    Font = new Font("Segoe UI", 8.5f)
                };
                var chkSamePw = new CheckBox
                {
                    Text = "Gunakan Master Password saat ini",
                    Checked = true,
                    AutoSize = true,
                    Location = new Point(18, 108),
                    ForeColor = Color.FromArgb(203, 213, 225),
                    Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                    Cursor = Cursors.Hand
                };
                var lblExpPw = new Label { Text = "Password File Ekspor (min. 6 karakter):", Location = new Point(18, 140), AutoSize = true, ForeColor = Color.FromArgb(148, 163, 184), Font = new Font("Segoe UI", 8.5f) };
                var txtExpPw = new TextBox { UseSystemPasswordChar = true, Width = 318, Location = new Point(18, 160), BackColor = Color.FromArgb(32, 36, 54), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle, Enabled = false };
                var lblExpCf = new Label { Text = "Konfirmasi Password Ekspor:", Location = new Point(18, 194), AutoSize = true, ForeColor = Color.FromArgb(148, 163, 184), Font = new Font("Segoe UI", 8.5f) };
                var txtExpCf = new TextBox { UseSystemPasswordChar = true, Width = 318, Location = new Point(18, 214), BackColor = Color.FromArgb(32, 36, 54), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle, Enabled = false };
                var lblJsonStatus = new Label { Location = new Point(18, 248), Size = new Size(318, 68), ForeColor = Color.FromArgb(248, 113, 113), Font = new Font("Segoe UI", 8.5f) };

                var btnSaveJson = new Button { Text = "Simpan Encrypted JSON...", Width = 318, Height = 42, Location = new Point(18, 338), BackColor = Color.FromArgb(37, 99, 235), FlatStyle = FlatStyle.Flat, ForeColor = Color.White, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), Cursor = Cursors.Hand };
                btnSaveJson.FlatAppearance.BorderSize = 0;
                btnSaveJson.HandleCreated += (s, e) => UIUtils.SetRounded(btnSaveJson, 12);

                pnlJson.Controls.AddRange(new Control[] { lblJsonTitle, lblJsonDesc, chkSamePw, lblExpPw, txtExpPw, lblExpCf, txtExpCf, lblJsonStatus, btnSaveJson });

                var btnCopyUri = new Button
                {
                    Text = "Salin URI",
                    Width = 170,
                    Height = 36,
                    Location = new Point(20, 482),
                    BackColor = Color.FromArgb(26, 30, 44),
                    FlatStyle = FlatStyle.Flat,
                    ForeColor = Color.FromArgb(90, 102, 125),
                    Font = new Font("Segoe UI", 9, FontStyle.Bold),
                    Cursor = Cursors.No,
                    Enabled = false
                };
                btnCopyUri.FlatAppearance.BorderSize = 0;
                btnCopyUri.HandleCreated += (s, e) => UIUtils.SetRounded(btnCopyUri, 12);

                var expToolTip = new ToolTip();
                expToolTip.SetToolTip(btnCopyUri, "Salin URI dinonaktifkan demi keamanan");

                var btnClose = new Button { Text = "Tutup", Width = 170, Height = 36, Location = new Point(204, 482), BackColor = Color.FromArgb(37, 99, 235), FlatStyle = FlatStyle.Flat, ForeColor = Color.White, Font = new Font("Segoe UI", 9, FontStyle.Bold), Cursor = Cursors.Hand };
                btnClose.FlatAppearance.BorderSize = 0;
                btnClose.HandleCreated += (s, e) => UIUtils.SetRounded(btnClose, 12);

                int slideIndex = 0;
                bool isEncrypting = false;

                chkSamePw.CheckedChanged += (s, e) =>
                {
                    bool custom = !chkSamePw.Checked;
                    txtExpPw.Enabled = custom;
                    txtExpCf.Enabled = custom;
                    if (!custom)
                    {
                        txtExpPw.Clear();
                        txtExpCf.Clear();
                    }
                    else
                    {
                        txtExpPw.Focus();
                    }
                    lblJsonStatus.Text = "";
                };

                Action renderView = () =>
                {
                    int mode = cmbMode.SelectedIndex;
                    bool isJsonMode = mode == 2;

                    lblWarn.Visible = !isJsonMode;
                    picQr.Visible = !isJsonMode;
                    lblInfo.Visible = !isJsonMode;
                    btnPrev.Visible = !isJsonMode;
                    lblPage.Visible = !isJsonMode;
                    btnNext.Visible = !isJsonMode;
                    pnlJson.Visible = isJsonMode;

                    if (isJsonMode)
                    {
                        btnClose.BackColor = Color.FromArgb(38, 43, 63);
                        return;
                    }

                    btnClose.BackColor = Color.FromArgb(37, 99, 235);
                    bool isBatch = mode == 0;
                    List<QrSlide> slides = isBatch ? batchSlides : singleSlides;
                    if (slideIndex < 0) slideIndex = 0;
                    if (slideIndex >= slides.Count) slideIndex = slides.Count - 1;

                    if (isBatch && non30PeriodCount > 0)
                        lblWarn.Text = "Perhatian: " + non30PeriodCount + " akun periode != 30s jadi 30s.\nGoogle Auth: Transfer akun -> Impor akun.";
                    else if (isBatch)
                        lblWarn.Text = "Google Auth: Menu -> Transfer akun -> Impor akun -> Pindai QR.";
                    else
                        lblWarn.Text = "";

                    QrSlide slide = slides[slideIndex];
                    lblInfo.Text = slide.Title;
                    lblPage.Text = (slideIndex + 1) + " / " + slides.Count;
                    btnPrev.Enabled = slideIndex > 0;
                    btnNext.Enabled = slideIndex < slides.Count - 1;

                    Image old = picQr.Image;
                    try
                    {
                        Bitmap bmp = QrEncoder.RenderToBitmap(slide.Uri, 300);
                        picQr.SizeMode = bmp.Width <= picQr.Width ? PictureBoxSizeMode.CenterImage : PictureBoxSizeMode.Zoom;
                        picQr.Image = bmp;
                    }
                    catch (Exception ex)
                    {
                        picQr.Image = null;
                        lblWarn.Text = "Gagal render QR: " + ex.Message;
                    }
                    if (old != null) old.Dispose();
                };

                btnSaveJson.Click += (s, e) =>
                {
                    if (isEncrypting) return;
                    if (derivedKey == null)
                    {
                        lblJsonStatus.ForeColor = Color.FromArgb(248, 113, 113);
                        lblJsonStatus.Text = "Sesi vault terkunci.";
                        return;
                    }

                    byte[] expPwBytes = null;
                    if (chkSamePw.Checked)
                    {
                        expPwBytes = (byte[])verifiedPwBytes.Clone();
                    }
                    else
                    {
                        if (txtExpPw.Text.Length < 6)
                        {
                            lblJsonStatus.ForeColor = Color.FromArgb(248, 113, 113);
                            lblJsonStatus.Text = "Password ekspor minimal 6 karakter.";
                            return;
                        }
                        if (txtExpPw.Text != txtExpCf.Text)
                        {
                            lblJsonStatus.ForeColor = Color.FromArgb(248, 113, 113);
                            lblJsonStatus.Text = "Konfirmasi password tidak cocok.";
                            return;
                        }
                        expPwBytes = Encoding.UTF8.GetBytes(txtExpPw.Text);
                    }

                    string targetPath = null;
                    using (var sfd = new SaveFileDialog
                    {
                        Title = "Simpan Ekspor Encrypted JSON",
                        Filter = "Aegis Encrypted JSON (*.json)|*.json",
                        DefaultExt = "json",
                        FileName = "otp-helper-aegis-" + DateTime.Now.ToString("yyyyMMdd-HHmm") + ".json"
                    })
                    {
                        if (sfd.ShowDialog(dlg) != DialogResult.OK)
                        {
                            Array.Clear(expPwBytes, 0, expPwBytes.Length);
                            return;
                        }
                        targetPath = sfd.FileName;
                    }

                    byte[] plainDbBytes;
                    try
                    {
                        plainDbBytes = AegisExporter.BuildPlainDbUtf8(currentVault, derivedKey);
                    }
                    catch (Exception ex)
                    {
                        Array.Clear(expPwBytes, 0, expPwBytes.Length);
                        lblJsonStatus.ForeColor = Color.FromArgb(248, 113, 113);
                        lblJsonStatus.Text = "Gagal membaca data OTP: " + ex.Message;
                        return;
                    }

                    isEncrypting = true;
                    cmbMode.Enabled = false;
                    chkSamePw.Enabled = false;
                    txtExpPw.Enabled = false;
                    txtExpCf.Enabled = false;
                    btnSaveJson.Enabled = false;
                    btnClose.Enabled = false;
                    dlg.Cursor = Cursors.WaitCursor;
                    lblJsonStatus.ForeColor = Color.FromArgb(56, 189, 248);
                    lblJsonStatus.Text = "Mengenkripsi brankas (Scrypt + AES-256-GCM)...";

                    var worker = new Thread(() =>
                    {
                        string errMsg = null;
                        string tmp = targetPath + ".tmp";
                        try
                        {
                            string outJson = AegisExporter.EncryptPlainDbToAegisJson(plainDbBytes, expPwBytes);
                            File.WriteAllText(tmp, outJson, new UTF8Encoding(false));
                            if (File.Exists(targetPath)) File.Delete(targetPath);
                            File.Move(tmp, targetPath);
                        }
                        catch (Exception ex)
                        {
                            errMsg = ex.Message;
                            try { if (File.Exists(tmp)) File.Delete(tmp); } catch { }
                        }
                        finally
                        {
                            Array.Clear(plainDbBytes, 0, plainDbBytes.Length);
                            Array.Clear(expPwBytes, 0, expPwBytes.Length);
                        }

                        try
                        {
                            if (!dlg.IsDisposed && dlg.IsHandleCreated)
                            {
                                dlg.BeginInvoke((Action)(() =>
                                {
                                    if (dlg.IsDisposed) return;
                                    isEncrypting = false;
                                    cmbMode.Enabled = true;
                                    chkSamePw.Enabled = true;
                                    bool custom = !chkSamePw.Checked;
                                    txtExpPw.Enabled = custom;
                                    txtExpCf.Enabled = custom;
                                    btnSaveJson.Enabled = true;
                                    btnClose.Enabled = true;
                                    dlg.Cursor = Cursors.Default;

                                    if (errMsg == null)
                                    {
                                        lblJsonStatus.ForeColor = Color.FromArgb(52, 211, 153);
                                        lblJsonStatus.Text = "✓ Tersimpan: " + Path.GetFileName(targetPath);
                                    }
                                    else
                                    {
                                        lblJsonStatus.ForeColor = Color.FromArgb(248, 113, 113);
                                        lblJsonStatus.Text = "Gagal ekspor JSON: " + errMsg;
                                    }
                                }));
                            }
                        }
                        catch { }
                    });
                    worker.IsBackground = true;
                    worker.Start();
                };

                cmbMode.SelectedIndexChanged += (s, e) => { slideIndex = 0; renderView(); };
                btnPrev.Click += (s, e) => { slideIndex--; renderView(); };
                btnNext.Click += (s, e) => { slideIndex++; renderView(); };
                btnClose.Click += (s, e) => { if (!isEncrypting) dlg.Close(); };

                dlg.CancelButton = btnClose;
                dlg.FormClosing += (s, e) => { if (isEncrypting) e.Cancel = true; };
                dlg.FormClosed += (s, e) =>
                {
                    expToolTip.Dispose();
                    if (picQr.Image != null) { picQr.Image.Dispose(); picQr.Image = null; }
                    batchSlides.Clear();
                    singleSlides.Clear();
                };

                dlg.Controls.AddRange(new Control[] { lblMode, cmbMode, lblWarn, picQr, lblInfo, btnPrev, lblPage, btnNext, pnlJson, btnCopyUri, btnClose });
                renderView();
                dlg.ShowDialog(this);
            }
        }

        private void OpenChangePasswordDialog()
        {
            var dlg = new Form
            {
                Text = "Ubah Master Password",
                Size = new Size(360, 340),
                StartPosition = FormStartPosition.CenterParent,
                BackColor = Color.FromArgb(20, 23, 34),
                ForeColor = Color.White,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false
            };

            var lblOld = new Label { Text = "Password Lama:", Location = new Point(25, 20), AutoSize = true, ForeColor = Color.FromArgb(203, 213, 225) };
            var txtOld = new TextBox { UseSystemPasswordChar = true, Width = 290, Location = new Point(25, 42), BackColor = Color.FromArgb(28, 32, 48), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle };

            var lblNew = new Label { Text = "Password Baru (min 6 karakter):", Location = new Point(25, 80), AutoSize = true, ForeColor = Color.FromArgb(203, 213, 225) };
            var txtNew = new TextBox { UseSystemPasswordChar = true, Width = 290, Location = new Point(25, 102), BackColor = Color.FromArgb(28, 32, 48), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle };

            var lblCf = new Label { Text = "Konfirmasi Password Baru:", Location = new Point(25, 140), AutoSize = true, ForeColor = Color.FromArgb(203, 213, 225) };
            var txtCf = new TextBox { UseSystemPasswordChar = true, Width = 290, Location = new Point(25, 162), BackColor = Color.FromArgb(28, 32, 48), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle };

            var lblErr = new Label { ForeColor = Color.FromArgb(248, 113, 113), Location = new Point(25, 195), AutoSize = true };
            
            var btnSave = new Button { Text = "Ubah Password", Width = 140, Height = 36, Location = new Point(175, 230), BackColor = Color.FromArgb(37, 99, 235), FlatStyle = FlatStyle.Flat, ForeColor = Color.White, Font = new Font("Segoe UI", 9, FontStyle.Bold), Cursor = Cursors.Hand };
            btnSave.FlatAppearance.BorderSize = 0;
            btnSave.HandleCreated += (s, e) => UIUtils.SetRounded(btnSave, 12);

            var btnCancel = new Button { Text = "Batal", Width = 140, Height = 36, Location = new Point(25, 230), BackColor = Color.FromArgb(38, 43, 63), FlatStyle = FlatStyle.Flat, ForeColor = Color.White, Cursor = Cursors.Hand };
            btnCancel.FlatAppearance.BorderSize = 0;
            btnCancel.HandleCreated += (s, e) => UIUtils.SetRounded(btnCancel, 12);

            btnCancel.Click += (s, e) => dlg.Close();
            btnSave.Click += (s, e) =>
            {
                if (!Crypto.VerifyPassword(txtOld.Text, saltBytes, currentVault.MasterHash)) { lblErr.Text = "Password lama salah."; return; }
                if (txtNew.Text.Length < 6) { lblErr.Text = "Password baru minimal 6 karakter."; return; }
                if (txtNew.Text != txtCf.Text) { lblErr.Text = "Konfirmasi password tidak cocok."; return; }

                byte[] newSalt = new byte[32];
                using (var rng = new RNGCryptoServiceProvider()) rng.GetBytes(newSalt);

                foreach (var it in currentVault.Items)
                {
                    string plain = Crypto.Decrypt(it.EncryptedSecret, it.Iv, txtOld.Text, saltBytes);
                    string enc;
                    string iv;
                    Crypto.Encrypt(plain, txtNew.Text, newSalt, out enc, out iv);
                    it.EncryptedSecret = enc;
                    it.Iv = iv;
                }

                currentVault.MasterHash = Crypto.HashPassword(txtNew.Text, newSalt);
                currentVault.Salt = Convert.ToBase64String(newSalt);
                Storage.Save(currentVault);

                ClearDerivedKey();
                derivedKey = Crypto.DeriveKey(txtNew.Text, newSalt);
                saltBytes = newSalt;
                dlg.Close();
            };

            dlg.Controls.AddRange(new Control[] { lblOld, txtOld, lblNew, txtNew, lblCf, txtCf, lblErr, btnCancel, btnSave });
            dlg.ShowDialog(this);
        }

        private void OpenAboutDialog()
        {
            var dlg = new Form
            {
                Text = "Tentang OTP Helper",
                Size = new Size(360, 310),
                StartPosition = FormStartPosition.CenterParent,
                BackColor = Color.FromArgb(20, 23, 34),
                ForeColor = Color.White,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false
            };

            int topY = 20;
            if (appLogo != null)
            {
                var pic = new PictureBox
                {
                    Image = appLogo,
                    SizeMode = PictureBoxSizeMode.Zoom,
                    Size = new Size(48, 48),
                    Location = new Point((dlg.ClientSize.Width - 48) / 2, topY)
                };
                dlg.Controls.Add(pic);
                topY += 56;
            }

            var lblTitle = new Label { Text = "OTP Helper " + AppVersion, Font = new Font("Segoe UI", 13, FontStyle.Bold), AutoSize = false, Size = new Size(310, 28), Location = new Point(25, topY), TextAlign = ContentAlignment.MiddleCenter, ForeColor = Color.White };
            topY += 28;

            var lblAuthor = new Label { Text = "Tio Multazem\n© 2026 Kabupaten Tabalong", AutoSize = false, Size = new Size(310, 34), Location = new Point(25, topY), TextAlign = ContentAlignment.MiddleCenter, ForeColor = Color.FromArgb(148, 163, 184), Font = new Font("Segoe UI", 8.5f) };
            topY += 42;

            var lblIconAttr = new Label { Text = "Icon: Secret icons created by IwitoStudio - Flaticon", AutoSize = false, Size = new Size(310, 18), Location = new Point(25, topY), TextAlign = ContentAlignment.MiddleCenter, ForeColor = Color.FromArgb(56, 189, 248), Font = new Font("Segoe UI", 8f, FontStyle.Underline), Cursor = Cursors.Hand };
            lblIconAttr.Click += (s, e) =>
            {
                try { System.Diagnostics.Process.Start("https://www.flaticon.com/free-icons/secret"); } catch { }
            };
            topY += 32;

            var btnClose = new Button { Text = "Tutup", Width = 110, Height = 34, Location = new Point((dlg.ClientSize.Width - 110) / 2, topY), BackColor = Color.FromArgb(37, 99, 235), FlatStyle = FlatStyle.Flat, ForeColor = Color.White, Font = new Font("Segoe UI", 9, FontStyle.Bold), Cursor = Cursors.Hand };
            btnClose.FlatAppearance.BorderSize = 0;
            btnClose.HandleCreated += (s, e) => UIUtils.SetRounded(btnClose, 10);
            btnClose.Click += (s, e) => dlg.Close();

            dlg.Controls.AddRange(new Control[] { lblTitle, lblAuthor, lblIconAttr, btnClose });
            dlg.ShowDialog(this);
        }

        private void OnTick(object sender, EventArgs e)
        {
            if (derivedKey != null && currentVault != null && currentVault.AutoLock5Min && (DateTime.UtcNow - lastActivity).TotalMinutes >= 5)
            {
                LockApp();
                return;
            }

            if (derivedKey == null || activeCards.Count == 0) return;

            long now = (long)(DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;

            foreach (var kv in activeCards)
            {
                var card = kv.Value;
                int period = card.Item.Period;
                int rem = period - (int)(now % period);

                card.Pbar.Value = Math.Max(0, Math.Min(rem, period));
                card.LblTimer.Text = rem + "s";
                card.LblTimer.ForeColor = rem <= 5 ? Color.FromArgb(248, 113, 113) : Color.FromArgb(148, 163, 184);

                long step = now / period;
                if (step != card.CurrentStep || card.CurrentCode == "ERROR")
                {
                    try
                    {
                        string secret = Crypto.DecryptWithKey(card.Item.EncryptedSecret, card.Item.Iv, derivedKey);
                        string code = Totp.Generate(secret, card.Item.Digits, card.Item.Period, card.Item.Algorithm);
                        card.CurrentCode = code;
                        card.CurrentStep = step;
                        string fmt = code != "ERROR" && code.Length >= 6 ? code.Substring(0, code.Length / 2) + " " + code.Substring(code.Length / 2) : code;
                        card.LblCode.Text = fmt;
                    }
                    catch { }
                }
            }
        }

        private void LockApp()
        {
            ClearDerivedKey();
            ShowLogin();
        }
    }

    // =======================================================================
    // Global Idle Tracker
    // =======================================================================
    public class ActivityFilter : IMessageFilter
    {
        private readonly Action onActivity;
        private readonly Action<int> onMouseWheel;
        public ActivityFilter(Action onActivity, Action<int> onMouseWheel)
        {
            this.onActivity = onActivity;
            this.onMouseWheel = onMouseWheel;
        }
        public bool PreFilterMessage(ref Message m)
        {
            const int WM_KEYDOWN = 0x0100;
            const int WM_MOUSEMOVE = 0x0200;
            const int WM_LBUTTONDOWN = 0x0201;
            const int WM_MOUSEWHEEL = 0x020A;
            if (m.Msg == WM_KEYDOWN || m.Msg == WM_MOUSEMOVE || m.Msg == WM_LBUTTONDOWN)
            {
                if (onActivity != null) onActivity();
            }
            else if (m.Msg == WM_MOUSEWHEEL)
            {
                if (onActivity != null) onActivity();
                if (onMouseWheel != null)
                {
                    int delta = (short)(unchecked((int)(long)m.WParam) >> 16);
                    onMouseWheel(delta);
                }
            }
            return false;
        }
    }

    // =======================================================================
    // Program Entrypoint
    // =======================================================================
    static class Program
    {
        private static int resolvingEmbedded;

        private static Assembly ResolveEmbeddedAssembly(object sender, ResolveEventArgs args)
        {
            if (Interlocked.Exchange(ref resolvingEmbedded, 1) != 0) return null;
            try
            {
                string simpleName = new AssemblyName(args.Name).Name;
                if (!string.Equals(simpleName, "zxing", StringComparison.OrdinalIgnoreCase))
                    return null;

                var asm = Assembly.GetExecutingAssembly();
                string[] names = asm.GetManifestResourceNames();
                string target = null;
                for (int i = 0; i < names.Length; i++)
                {
                    if (names[i].IndexOf("zxing.dll", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        target = names[i];
                        break;
                    }
                }
                if (target == null) return null;

                using (Stream s = asm.GetManifestResourceStream(target))
                {
                    if (s == null) return null;
                    byte[] raw = new byte[s.Length];
                    int offset = 0;
                    while (offset < raw.Length)
                    {
                        int read = s.Read(raw, offset, raw.Length - offset);
                        if (read <= 0) break;
                        offset += read;
                    }
                    if (offset != raw.Length) return null;
                    return Assembly.Load(raw);
                }
            }
            catch
            {
                return null;
            }
            finally
            {
                Interlocked.Exchange(ref resolvingEmbedded, 0);
            }
        }

        [STAThread]
        static void Main()
        {
            AppDomain.CurrentDomain.AssemblyResolve += ResolveEmbeddedAssembly;
            RunApp();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void RunApp()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}
