namespace MacBridge;

sealed class SetupForm : Form
{
    private readonly System.Windows.Forms.Timer refresh = new() { Interval = 2000 };
    private static readonly Color Mint = Color.FromArgb(101, 232, 195);
    private static readonly Color Muted = Color.FromArgb(180, 196, 215);
    private static readonly Color Card = Color.FromArgb(32, 46, 63);

    public SetupForm(Icon icon, Func<bool> copy, Action port, Func<bool> listening, Func<long> contact)
    {
        Text = "MacBridge  •  Oppsett";
        Icon = icon;
        BackColor = Color.FromArgb(16, 26, 40);
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 10);
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(504, 555);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        var config = Config.Shared;

        Label Line(string text, int y, float size, Color color, bool bold = false)
        {
            var label = new Label {
                Text = text, ForeColor = color, AutoEllipsis = true, UseMnemonic = false,
                Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular),
                Bounds = new Rectangle(28, y, 448, (int)(size * 2.3 + 5))
            };
            Controls.Add(label);
            return label;
        }

        Button AddButton(string text, int x, int y, int width, bool primary = false)
        {
            var button = new Button {
                Text = text, FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand,
                BackColor = primary ? Mint : Card, ForeColor = primary ? BackColor : Color.White,
                Bounds = new Rectangle(x, y, width, 42)
            };
            button.FlatAppearance.BorderSize = 0;
            Controls.Add(button);
            return button;
        }

        Line("MACBRIDGE    /    WINDOWS", 24, 9, Mint, true);
        Line(SystemControl.ComputerName(), 49, 21, Color.White, true);
        var state = Line("", 104, 10, Mint);
        var address = Line("", 136, 11, Color.White);
        address.Width = 310;
        var change = AddButton("Endre port", 356, 126, 120);
        Line("Koble til Homey", 198, 15, Color.White, true);
        Line("1    Velg Legg til enhet → Mac Bridge → Windows PC.", 245, 10, Muted);
        Line("2    Velg denne PC-en eller skriv inn IP og port.", 274, 10, Muted);
        Line("3    Lim inn tokenet i Homey innen ett minutt.", 303, 10, Muted);
        var token = AddButton("Kopier token", 28, 344, 448, true);
        var startup = new CheckBox {
            Text = "Start i bakgrunnen når jeg logger på Windows",
            Bounds = new Rectangle(30, 405, 448, 34), Checked = config.StartWithWindows
        };
        Controls.Add(startup);
        startup.CheckedChanged += (_, _) => config.StartWithWindows = startup.Checked;
        Line("Tillat MacBridge på private nettverk i brannmuren.", 449, 10, Muted);
        AddButton("Lukk og kjør i bakgrunnen", 28, 489, 448).Click += (_, _) => Close();

        long copiedUntil = 0;
        void UpdateDetails()
        {
            var network = Sensors.PrimaryNetwork();
            address.Text = $"{network?.Ip ?? "Ingen IP-adresse"}    /    Port {config.Port}";
            var last = contact();
            state.ForeColor = listening() && network != null ? Mint : Color.Orange;
            state.Text = !listening() ? "Porten er utilgjengelig. Velg en annen port."
                : network == null ? "Sjekk nettverkstilkoblingen"
                : last == 0 ? "●   Klar for tilkobling" : $"●   Siste kontakt med klient   {new DateTime(last):g}";
            if (Environment.TickCount64 >= copiedUntil) token.Text = "Kopier token";
            startup.Checked = config.StartWithWindows;
        }
        token.Click += (_, _) => {
            if (!copy()) return;
            copiedUntil = Environment.TickCount64 + 60000;
            token.Text = "Kopiert   ✓   Lim inn i Homey";
        };
        change.Click += (_, _) => { port(); UpdateDetails(); };
        refresh.Tick += (_, _) => UpdateDetails();
        UpdateDetails();
        refresh.Start();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) refresh.Dispose();
        base.Dispose(disposing);
    }
}
