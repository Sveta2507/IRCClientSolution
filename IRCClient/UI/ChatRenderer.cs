using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace IRCClient.UI
{
    // Handles the visual rendering of text into a specific RichTextBox
    public static class ChatRenderer
    {
        // PInvoke for robust scrolling (fixes the "stuck at bottom" issue)
        private const int WM_VSCROLL = 0x115;
        private const int SB_BOTTOM = 7;
        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int wMsg, IntPtr wParam, IntPtr lParam);

        public static void AppendMessage(RichTextBox rtb, string text, Color color, FontStyle style = FontStyle.Regular)
        {
            if (rtb.IsDisposed) return;

            // 1. Suspend logic to prevent flicker (optional, but good for large updates)
            // rtb.SuspendLayout(); 

            // 2. Select end of text
            rtb.SelectionStart = rtb.TextLength;
            rtb.SelectionLength = 0;

            // 3. Set formatting
            rtb.SelectionColor = color;
            rtb.SelectionFont = new Font(rtb.Font, style);

            // 4. Append
            rtb.AppendText(text);

            // 5. Restore defaults
            rtb.SelectionColor = rtb.ForeColor;
            rtb.SelectionFont = rtb.Font;

            // 6. Force Scroll to bottom
            SendMessage(rtb.Handle, WM_VSCROLL, (IntPtr)SB_BOTTOM, IntPtr.Zero);
        }

        public static void AppendTimestamped(RichTextBox rtb, DateTime time, string user, string msg, Color color)
        {
            if (rtb.IsDisposed) return;

            // Time
            AppendMessage(rtb, $"[{time:HH:mm}] ", Color.Gray);

            // Username (Bold)
            if (!string.IsNullOrEmpty(user))
            {
                AppendMessage(rtb, $"<{user}> ", color, FontStyle.Bold);
            }

            // Message Body
            AppendMessage(rtb, $"{msg}\r\n", Color.Black);
        }

        public static void AppendSystem(RichTextBox rtb, string msg)
        {
            AppendMessage(rtb, $"[SYSTEM] {msg}\r\n", Color.Red, FontStyle.Italic);
        }
    }
}