// Historico dos arquivos enviados, guardado somente neste computador.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace EnviarGitHub
{
    class Historico : Form
    {
        static readonly string Arquivo = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"EnviarGitHub\historico.txt");

        // Uma linha por arquivo: data, repositorio, caminho, situacao e commit, separados por tabulacao.
        public static void Registrar(string url, Envio envio)
        {
            if (url.EndsWith(".git")) url = url.Substring(0, url.Length - 4);
            var fora = new HashSet<string>(envio.Ignorados, StringComparer.OrdinalIgnoreCase);
            var linhas = new StringBuilder();
            string quando = DateTime.Now.ToString("dd/MM/yyyy HH:mm");
            Action<List<string>, string> somar = delegate(List<string> nomes, string situacao)
            {
                foreach (string n in nomes)
                {
                    string caminho = n.Replace('\\', '/');
                    if (!fora.Contains(caminho))
                        linhas.AppendLine(string.Join("\t", new[] { quando, url, caminho, situacao, envio.Commit }));
                }
            };
            somar(envio.Feito.Novos, "Novo");
            somar(envio.Feito.Substituidos, "Substituído");
            Directory.CreateDirectory(Path.GetDirectoryName(Arquivo));
            File.AppendAllText(Arquivo, linhas.ToString(), Encoding.UTF8);
        }

        readonly ListView lista = new ListView();

        public Historico()
        {
            SuspendLayout();
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Text = "Histórico de envios";
            Font = new Font("Segoe UI", 10F);
            Icon = Tema.Icone();
            BackColor = Tema.Fundo;
            ClientSize = new Size(760, 460);
            MinimumSize = new Size(560, 320);
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            MinimizeBox = false;

            lista.Dock = DockStyle.Fill;
            lista.View = View.Details;
            lista.FullRowSelect = true;
            lista.ShowItemToolTips = true;
            lista.DoubleClick += delegate { Abrir(); };

            var rodape = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 56, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(8) };
            var fechar = new BotaoRelevo("Fechar", Tema.Azul, Color.White) { Width = 110, Height = 36, DialogResult = DialogResult.OK };
            var abrir = new BotaoRelevo("Ver no GitHub", Color.White, Tema.Azul) { Width = 140, Height = 36 };
            var limpar = new BotaoRelevo("Limpar histórico", Color.White, Tema.Azul) { Width = 150, Height = 36 };
            abrir.Click += delegate { Abrir(); };
            limpar.Click += delegate { Limpar(); };
            rodape.Controls.AddRange(new Control[] { fechar, abrir, limpar });
            CancelButton = fechar;

            Controls.Add(lista);
            Controls.Add(rodape);
            ResumeLayout(false);
            PerformLayout();
            Carregar();
        }

        void Carregar()
        {
            lista.Clear();
            float escala;
            using (var g = CreateGraphics()) escala = g.DpiX / 96F;
            lista.Columns.Add("Data", (int)(130 * escala));
            lista.Columns.Add("Arquivo", (int)(270 * escala));
            lista.Columns.Add("Situação", (int)(95 * escala));
            lista.Columns.Add("Repositório", (int)(230 * escala));

            if (!File.Exists(Arquivo)) return;
            string[] linhas = File.ReadAllLines(Arquivo, Encoding.UTF8);
            for (int i = linhas.Length - 1; i >= 0; i--)   // mais recentes primeiro
            {
                string[] c = linhas[i].Split('\t');
                if (c.Length < 5) continue;
                var item = new ListViewItem(new[] { c[0], c[2], c[3], c[1].Replace("https://github.com/", "") });
                item.Tag = c[1] + "/commit/" + c[4];
                item.ToolTipText = c[2];
                lista.Items.Add(item);
            }
        }

        void Abrir()
        {
            if (lista.SelectedItems.Count == 0) return;
            string endereco = (string)lista.SelectedItems[0].Tag;
            if (endereco.StartsWith("https://github.com/")) Process.Start(endereco);
        }

        void Limpar()
        {
            if (lista.Items.Count == 0) return;
            if (MessageBox.Show(this, "Apagar o histórico deste computador? Nada é apagado no GitHub.", "Limpar histórico",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
            File.Delete(Arquivo);
            Carregar();
        }
    }
}
