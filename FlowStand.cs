using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

sealed class FlowStand : Form
{
    [DllImport("user32.dll")]
    static extern IntPtr LoadCursorW(IntPtr instance, IntPtr id);

    // WinForms Cursors.Hand can use its own resource instead of the theme's IDC_HAND.
    readonly Cursor hand = new Cursor(LoadCursorW(IntPtr.Zero, new IntPtr(32649)));
    readonly Color ink = Color.FromArgb(26, 35, 52);
    readonly Color blue = Color.FromArgb(42, 84, 218);
    readonly Label button, count, grip;
    int clicks, offset;
    bool pressed, dragging;
    const int LeftStop = 48, RightStop = 672;

    Label Tile(string text, int x, int y, int width, int height, int size, Color background)
    {
        Label label = new Label {
            Bounds = new Rectangle(x, y, width, height),
            Text = text, TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI", size, FontStyle.Regular, GraphicsUnit.Pixel),
            ForeColor = ink, BackColor = background, UseMnemonic = false
        };
        Controls.Add(label);
        return label;
    }

    static readonly Rectangle Header = new Rectangle(0, 0, 880, 72);

    protected override void WndProc(ref Message m)
    {
        const int WM_NCHITTEST = 0x84, HTCLIENT = 1, HTCAPTION = 2;
        base.WndProc(ref m);
        if (m.Msg != WM_NCHITTEST || m.Result != new IntPtr(HTCLIENT)) return;
        Point screen = new Point(unchecked((int)m.LParam.ToInt64()));
        if (Header.Contains(PointToClient(screen))) m.Result = new IntPtr(HTCAPTION);
    }

    // Paint directly so child controls never intercept window dragging.
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.FillRectangle(Brushes.White, Header);
        using (Font title = new Font("Segoe UI", 29, FontStyle.Regular, GraphicsUnit.Pixel))
        using (Font hint = new Font("Segoe UI", 18, FontStyle.Regular, GraphicsUnit.Pixel))
        {
            const TextFormatFlags align = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine;
            Rectangle row = Rectangle.Inflate(Header, -44, 0);
            TextRenderer.DrawText(e.Graphics, "CursorFlow", title, row, ink, align);
            TextRenderer.DrawText(e.Graphics, "Drag this bar to move the window", hint, row, blue, align | TextFormatFlags.HorizontalCenter);
            TextRenderer.DrawText(e.Graphics, "Reset   R", hint, row, ink, align | TextFormatFlags.Right);
        }
    }

    FlowStand()
    {
        Text = "CursorFlow  /  Cursor Test";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        ShowIcon = false;
        AutoScaleMode = AutoScaleMode.None;
        ClientSize = new Size(880, 540);
        BackColor = Color.FromArgb(239, 242, 248);
        KeyPreview = true;
        DoubleBuffered = true;

        button = Tile("Click me", 48, 92, 520, 108, 27, blue);
        button.ForeColor = Color.White;
        button.Cursor = hand;
        count = Tile("Clicks   0", 584, 92, 248, 108, 22, Color.White);
        button.MouseDown += delegate(object sender, MouseEventArgs e) {
            if (e.Button != MouseButtons.Left) return;
            pressed = button.Capture = true;
            button.Text = "Pressed";
            button.BackColor = ink;
        };
        button.MouseUp += delegate(object sender, MouseEventArgs e) {
            if (e.Button != MouseButtons.Left) return;
            if (pressed && button.ClientRectangle.Contains(e.Location))
                count.Text = "Clicks   " + (++clicks);
            ReleaseButton();
        };
        button.MouseCaptureChanged += delegate { if (!button.Capture) ReleaseButton(); };

        Tile("Cursor transitions", 48, 218, 300, 44, 19, BackColor).TextAlign = ContentAlignment.MiddleLeft;
        string[] names = { "Arrow", "Hand", "Text", "Resize", "Crosshair" };
        Cursor[] shapes = { Cursors.Arrow, hand, Cursors.IBeam, Cursors.SizeWE, Cursors.Cross };
        for (int i = 0; i < names.Length; i++) {
            Label zone = Tile(names[i], 48 + i * 157, 268, 156, 100, 21, Color.White);
            zone.Cursor = shapes[i];
            zone.MouseEnter += delegate { zone.BackColor = Color.FromArgb(217, 228, 255); };
            zone.MouseLeave += delegate { zone.BackColor = Color.White; };
        }

        Tile("Drag the block", 48, 386, 400, 44, 19, BackColor).TextAlign = ContentAlignment.MiddleLeft;
        grip = Tile("↔", LeftStop, 436, 160, 68, 34, ink);
        grip.ForeColor = Color.White;
        grip.Cursor = hand;
        Tile("", LeftStop, 436, 784, 68, 16, Color.White);
        grip.BringToFront();
        grip.MouseDown += delegate(object sender, MouseEventArgs e) {
            if (e.Button != MouseButtons.Left) return;
            offset = e.X;
            dragging = grip.Capture = true;
            grip.BackColor = blue;
        };
        grip.MouseMove += delegate(object sender, MouseEventArgs e) {
            if (dragging) grip.Left = Math.Max(LeftStop, Math.Min(RightStop, grip.Left + e.X - offset));
        };
        grip.MouseUp += delegate(object sender, MouseEventArgs e) {
            if (e.Button == MouseButtons.Left) grip.Capture = false;
        };
        grip.MouseCaptureChanged += delegate {
            if (!grip.Capture) { dragging = false; grip.BackColor = ink; }
        };
        KeyDown += delegate(object sender, KeyEventArgs e) {
            if (e.KeyCode != Keys.R) return;
            ReleaseButton();
            grip.Capture = false;
            grip.Left = LeftStop;
            clicks = 0;
            count.Text = "Clicks   0";
        };
    }

    void ReleaseButton()
    {
        pressed = false;
        button.Capture = false;
        button.Text = "Click me";
        button.BackColor = blue;
    }

    [STAThread]
    static void Main()
    {
        System.Threading.Thread.CurrentThread.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo("en-US");
        Application.EnableVisualStyles();
        Application.Run(new FlowStand());
    }
}
