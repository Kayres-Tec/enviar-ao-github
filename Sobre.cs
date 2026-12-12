// Janela "Sobre": mostra os mesmos textos publicados na pagina do projeto.
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Text;
using System.Windows.Forms;

namespace EnviarGitHub
{
    class Sobre : Form
    {
        public Sobre()
        {
            SuspendLayout();
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Text = "Sobre o Enviar ao GitHub";
            Font = new Font("Segoe UI", 10F);
            Icon = Tema.Icone();
            BackColor = Tema.Fundo;
            ClientSize = new Size(640, 520);
            MinimumSize = new Size(520, 420);
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            MinimizeBox = false;

            var abas = new TabControl { Dock = DockStyle.Fill, Padding = new Point(12, 5) };
            Aba(abas, "Sobre", "SOBRE.md");
            Aba(abas, "Privacidade", "PRIVACIDADE.md");
            Aba(abas, "Segurança", "SEGURANCA.md");
            Aba(abas, "Licença", "LICENSE");

            var rodape = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 56, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(8) };
            var fechar = new BotaoRelevo("Fechar", Tema.Azul, Color.White) { Width = 120, Height = 36, DialogResult = DialogResult.OK };
            rodape.Controls.Add(fechar);
            AcceptButton = fechar;
            CancelButton = fechar;

            Controls.Add(abas);
            Controls.Add(rodape);
            ResumeLayout(false);
            PerformLayout();
        }

        static void Aba(TabControl abas, string titulo, string recurso)
        {
            string texto;
            using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(recurso))
            using (var r = new StreamReader(s, Encoding.UTF8))
                texto = r.ReadToEnd();

            var caixa = new RichTextBox
            {
                Dock = DockStyle.Fill, ReadOnly = true, BorderStyle = BorderStyle.None,
                BackColor = Color.White, ForeColor = Tema.Marinho,
                Text = texto.Replace("**", "").Replace("# ", "").Replace("#", "")
            };
            var pagina = new TabPage(titulo) { BackColor = Color.White, Padding = new Padding(12) };
            pagina.Controls.Add(caixa);
            abas.TabPages.Add(pagina);
        }
    }
}
