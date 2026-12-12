// Identidade visual: cores, botao em relevo e logo.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Windows.Forms;

namespace EnviarGitHub
{
    static class Tema
    {
        public static readonly Color Marinho = ColorTranslator.FromHtml("#111A2E");
        public static readonly Color Azul = ColorTranslator.FromHtml("#1F41A8");
        public static readonly Color Verde = ColorTranslator.FromHtml("#10857C");
        public static readonly Color Agua = ColorTranslator.FromHtml("#7FE3DE");
        public static readonly Color Fundo = ColorTranslator.FromHtml("#F3F5F9");
        public static readonly Color Cinza = ColorTranslator.FromHtml("#5B6780");

        public static Image Logo()
        {
            using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("logo.png"))
                return new Bitmap(Image.FromStream(s));
        }

        public static Icon Icone()
        {
            return Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location);
        }
    }

    // Barra de progresso em relevo: laranja, verde e azul, com o percentual. Sem animacao.
    class BarraProgresso : Control
    {
        static readonly Color Laranja = ColorTranslator.FromHtml("#F5861F");
        static readonly Color Meio = ColorTranslator.FromHtml("#1FA855");
        static readonly Color Fim = ColorTranslator.FromHtml("#1F63D6");
        int valor;

        public BarraProgresso()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.Selectable, false);
        }

        public int Value
        {
            get { return valor; }
            set
            {
                valor = Math.Max(0, Math.Min(100, value));
                AccessibleName = "Progresso: " + valor + "%";
                Invalidate();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Parent == null ? Tema.Fundo : Parent.BackColor);
            if (Width < 20 || Height < 10) return;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            var trilho = new Rectangle(0, 0, Width - 1, Height - 2);
            var area = new Rectangle(0, 0, Width, Height);

            // trilho afundado: sombra em cima e brilho na borda de baixo
            using (var luz = Pilula(new Rectangle(0, 1, trilho.Width, trilho.Height)))
                g.FillPath(Brushes.White, luz);
            using (var fundo = Pilula(trilho))
            using (var pincel = new LinearGradientBrush(area, ColorTranslator.FromHtml("#B9C1D1"), ColorTranslator.FromHtml("#E6EAF2"), 90F))
            using (var borda = new Pen(ColorTranslator.FromHtml("#9AA4B8")))
            {
                g.FillPath(pincel, fundo);
                g.DrawPath(borda, fundo);
            }

            var dentro = Rectangle.Inflate(trilho, -2, -2);
            int largura = dentro.Width * valor / 100;
            var cheio = new Rectangle(dentro.X, dentro.Y, Math.Max(largura, valor > 0 ? dentro.Height : 0), dentro.Height);
            if (cheio.Width > 0)
            {
                using (var forma = Pilula(cheio))
                {
                    // o degrade cobre o trilho inteiro, entao as cores aparecem conforme a barra avanca
                    using (var cores = new LinearGradientBrush(area, Laranja, Fim, 0F))
                    {
                        cores.InterpolationColors = new ColorBlend
                        {
                            Colors = new[] { Laranja, Meio, Fim },
                            Positions = new[] { 0F, 0.5F, 1F }
                        };
                        g.FillPath(cores, forma);
                    }
                    // volume: brilho na metade de cima e sombra embaixo
                    using (var volume = new LinearGradientBrush(area, Color.White, Color.Black, 90F))
                    {
                        volume.InterpolationColors = new ColorBlend
                        {
                            Colors = new[] { Color.FromArgb(150, Color.White), Color.FromArgb(45, Color.White),
                                             Color.FromArgb(0, Color.Black), Color.FromArgb(85, Color.Black) },
                            Positions = new[] { 0F, 0.45F, 0.55F, 1F }
                        };
                        g.FillPath(volume, forma);
                    }
                }
            }

            // percentual: escuro sobre o trilho e branco sobre a parte preenchida
            const TextFormatFlags centro = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
                | TextFormatFlags.SingleLine | TextFormatFlags.PreserveGraphicsClipping;
            string texto = valor + "%";
            TextRenderer.DrawText(g, texto, Font, trilho, Tema.Marinho, centro);
            if (cheio.Width > 0)
            {
                g.SetClip(cheio);
                var sombra = trilho;
                sombra.Offset(1, 1);
                TextRenderer.DrawText(g, texto, Font, sombra, Color.FromArgb(40, 40, 60), centro);
                TextRenderer.DrawText(g, texto, Font, trilho, Color.White, centro);
                g.ResetClip();
            }
        }

        static GraphicsPath Pilula(Rectangle r)
        {
            var p = new GraphicsPath();
            p.AddArc(r.X, r.Y, r.Height, r.Height, 90, 180);
            p.AddArc(r.Right - r.Height, r.Y, r.Height, r.Height, 270, 180);
            p.CloseFigure();
            return p;
        }
    }

    // Botao com sombra: afunda quando clicado.
    class BotaoRelevo : Button
    {
        readonly Color cor, texto;
        bool sobre, apertado;

        public BotaoRelevo(string rotulo, Color cor, Color texto)
        {
            this.cor = cor;
            this.texto = texto;
            Text = rotulo;
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }

        public override Size GetPreferredSize(Size proposto)
        {
            Size t = TextRenderer.MeasureText(Text, Font);
            return new Size(t.Width + t.Height * 2, t.Height * 2);
        }

        protected override void OnMouseEnter(EventArgs e) { sobre = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { sobre = apertado = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { apertado = e.Button == MouseButtons.Left; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { apertado = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Space) { apertado = true; Invalidate(); } base.OnKeyDown(e); }
        protected override void OnKeyUp(KeyEventArgs e) { apertado = false; Invalidate(); base.OnKeyUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Parent == null ? Tema.Fundo : Parent.BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            int relevo = Math.Max(3, (int)(g.DpiY / 24));
            int desce = apertado ? relevo - 1 : 0;
            var face = new Rectangle(0, desce, Width - 1, Height - relevo - 1);

            Color baseCor = Enabled ? cor : ColorTranslator.FromHtml("#B8C0CF");
            Color corTexto = Enabled ? texto : Color.White;

            using (var sombra = Arredondado(new Rectangle(0, relevo, face.Width, face.Height), relevo * 2))
            using (var pincel = new SolidBrush(ControlPaint.Dark(baseCor, 0.1F)))
                g.FillPath(pincel, sombra);

            Color cima = ControlPaint.Light(baseCor, sobre && !apertado ? 0.55F : 0.3F);
            using (var contorno = Arredondado(face, relevo * 2))
            using (var pincel = new LinearGradientBrush(new Rectangle(0, face.Y - 1, Width, face.Height + 2), cima, baseCor, 90F))
            using (var borda = new Pen(ControlPaint.Dark(baseCor, 0.02F)))
            {
                g.FillPath(pincel, contorno);
                g.DrawPath(borda, contorno);
                if (Focused && ShowFocusCues)
                    using (var foco = new Pen(corTexto) { DashStyle = DashStyle.Dot })
                        g.DrawRectangle(foco, face.X + relevo, face.Y + relevo, face.Width - relevo * 2, face.Height - relevo * 2);
            }
            TextRenderer.DrawText(g, Text, Font, face, corTexto,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }

        static GraphicsPath Arredondado(Rectangle r, int raio)
        {
            int d = raio * 2;
            var p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
    }
}
