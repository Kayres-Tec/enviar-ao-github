// Janela do aplicativo.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

namespace EnviarGitHub
{
    class Janela : Form
    {
        readonly TextBox repo = new TextBox();
        readonly TextBox pasta = new TextBox();
        readonly TextBox mensagem = new TextBox();
        readonly ListBox lista = new ListBox();
        readonly TextBox registro = new TextBox();
        readonly BotaoRelevo enviar = new BotaoRelevo("Enviar para o GitHub", Tema.Verde, Color.White);
        readonly TableLayoutPanel grade = new TableLayoutPanel();
        readonly BarraProgresso barra = new BarraProgresso();
        readonly Label situacao = new Label();
        string nome = "", email = "";
        bool ocupado;

        static readonly string Dados = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "EnviarGitHub");
        static readonly string Config = Path.Combine(Dados, "config.txt");

        [STAThread]
        static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new Janela(args));
        }

        Janela(string[] args)
        {
            SuspendLayout();
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Text = "Enviar ao GitHub";
            Icon = Tema.Icone();
            Font = new Font("Segoe UI", 10F);
            BackColor = Tema.Fundo;
            ForeColor = Tema.Marinho;
            ClientSize = new Size(660, 764);
            MinimumSize = new Size(560, 560);
            StartPosition = FormStartPosition.CenterScreen;
            AllowDrop = true;

            grade.Dock = DockStyle.Fill;
            grade.Padding = new Padding(20, 8, 20, 4);
            grade.ColumnCount = 1;
            grade.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            var rodape = new Label
            {
                Text = "Versão " + Application.ProductVersion.Substring(0, 5) + "  ·  Kayres-Tec & D 2026  ·  Licença MIT",
                Dock = DockStyle.Bottom, Height = 26, UseMnemonic = false, TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Tema.Cinza, Font = new Font("Segoe UI", 8.5F)
            };
            Controls.Add(grade);
            Controls.Add(rodape);
            Controls.Add(Cabecalho());

            Linha(Rotulo("Repositório (ex.: https://github.com/usuario/projeto)"));
            Linha(repo);
            Linha(Rotulo("Pasta dentro do repositório (opcional)"));
            Linha(pasta);
            Linha(Rotulo("Arraste arquivos ou pastas para cá"));
            lista.SelectionMode = SelectionMode.MultiExtended;
            lista.HorizontalScrollbar = true;
            lista.IntegralHeight = false;
            lista.BorderStyle = BorderStyle.FixedSingle;
            Linha(lista, 55);

            var botoes = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0) };
            botoes.Controls.Add(Botao("Adicionar arquivos", delegate { EscolherArquivos(); }));
            botoes.Controls.Add(Botao("Adicionar pasta", delegate { EscolherPasta(); }));
            botoes.Controls.Add(Botao("Remover", delegate { Remover(); }));
            Linha(botoes);

            Linha(Rotulo("Descrição do envio (opcional)"));
            Linha(mensagem);

            enviar.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            enviar.Height = 52;
            enviar.Margin = new Padding(3, 12, 3, 8);
            enviar.Click += delegate { Enviar(); };
            Linha(enviar);

            situacao.Text = "Pronto para enviar.";
            situacao.AutoSize = false;
            situacao.Height = 22;
            situacao.AutoEllipsis = true;
            situacao.UseMnemonic = false;
            situacao.ForeColor = Tema.Cinza;
            Linha(situacao);
            barra.Height = 30;
            barra.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            Linha(barra);

            registro.Multiline = true;
            registro.ReadOnly = true;
            registro.BackColor = Color.White;
            registro.BorderStyle = BorderStyle.FixedSingle;
            registro.ScrollBars = ScrollBars.Vertical;
            Linha(registro, 45);
            ResumeLayout(false);
            PerformLayout();

            DragEnter += delegate(object s, DragEventArgs e)
            {
                e.Effect = !ocupado && e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
            };
            DragDrop += delegate(object s, DragEventArgs e) { Adicionar((string[])e.Data.GetData(DataFormats.FileDrop)); };
            lista.KeyDown += delegate(object s, KeyEventArgs e) { if (e.KeyCode == Keys.Delete) Remover(); };
            FormClosing += delegate(object s, FormClosingEventArgs e)
            {
                if (ocupado) { e.Cancel = true; Log("Aguarde o envio terminar."); }
            };

            if (File.Exists(Config))
            {
                string[] c = File.ReadAllLines(Config);
                if (c.Length > 0) repo.Text = c[0];
                if (c.Length > 1) pasta.Text = c[1];
                if (c.Length > 3) { nome = c[2]; email = c[3]; }
            }
            Load += delegate { AjustarATela(Screen.FromControl(this).WorkingArea); };
            Adicionar(args);
        }

        // Em telas pequenas ou com zoom alto, a janela encolhe para caber inteira.
        void AjustarATela(Rectangle area)
        {
            MinimumSize = new Size(Math.Min(MinimumSize.Width, area.Width), Math.Min(MinimumSize.Height, area.Height));
            Size = new Size(Math.Min(Width, area.Width), Math.Min(Height, area.Height));
            Location = new Point(area.Left + (area.Width - Width) / 2, area.Top + (area.Height - Height) / 2);

            // Se ficar baixa demais, o conteudo rola em vez de espremer a lista.
            using (var g = CreateGraphics())
            {
                grade.AutoScroll = true;
                grade.AutoScrollMinSize = new Size(0, (int)(624 * g.DpiY / 96));
            }
        }

        void Linha(Control c, int porcento = 0)
        {
            grade.RowStyles.Add(porcento == 0 ? new RowStyle(SizeType.AutoSize) : new RowStyle(SizeType.Percent, porcento));
            c.Dock = DockStyle.Fill;
            grade.Controls.Add(c, 0, grade.RowStyles.Count - 1);
        }

        static Label Rotulo(string texto)
        {
            return new Label { Text = texto, AutoSize = true, Margin = new Padding(3, 8, 3, 2) };
        }

        static Button Botao(string texto, EventHandler acao)
        {
            var b = new BotaoRelevo(texto, Color.White, Tema.Azul) { AutoSize = true, Margin = new Padding(3, 4, 8, 2) };
            b.Click += acao;
            return b;
        }

        Panel Cabecalho()
        {
            var topo = new Panel { Dock = DockStyle.Top, Height = 80, BackColor = Tema.Marinho };
            topo.Controls.Add(new PictureBox { Image = Tema.Logo(), SizeMode = PictureBoxSizeMode.Zoom, Bounds = new Rectangle(16, 12, 56, 56) });
            topo.Controls.Add(new Label { Text = "Enviar ao GitHub", AutoSize = true, Location = new Point(84, 12),
                ForeColor = Color.White, Font = new Font("Segoe UI Semibold", 17F) });
            topo.Controls.Add(new Label { Text = "Tecnologia & Desenvolvimento", UseMnemonic = false, AutoSize = true, Location = new Point(87, 48), ForeColor = Tema.Agua });
            var sobre = new BotaoRelevo("Sobre", Tema.Azul, Color.White) { Bounds = new Rectangle(540, 22, 100, 36), Anchor = AnchorStyles.Top | AnchorStyles.Right };
            sobre.Click += delegate { using (var d = new Sobre()) d.ShowDialog(this); };
            topo.Width = 660;
            sobre.Left = 540;
            topo.Controls.Add(sobre);
            var historico = new BotaoRelevo("Histórico", Tema.Azul, Color.White) { Bounds = new Rectangle(428, 22, 104, 36), Anchor = AnchorStyles.Top | AnchorStyles.Right };
            historico.Click += delegate { using (var d = new Historico()) d.ShowDialog(this); };
            topo.Controls.Add(historico);
            return topo;
        }

        void Adicionar(string[] caminhos)
        {
            if (ocupado) return;
            foreach (string c in caminhos)
            {
                if (!(File.Exists(c) || Directory.Exists(c)) || lista.Items.Contains(c)) continue;
                if (Envio.EhUnidadeInteira(c)) Log("Não é possível enviar uma unidade inteira (" + c + "). Escolha arquivos ou pastas.");
                else lista.Items.Add(c);
            }
        }

        void EscolherArquivos()
        {
            using (var d = new OpenFileDialog { Multiselect = true })
                if (d.ShowDialog(this) == DialogResult.OK) Adicionar(d.FileNames);
        }

        void EscolherPasta()
        {
            using (var d = new FolderBrowserDialog())
                if (d.ShowDialog(this) == DialogResult.OK) Adicionar(new[] { d.SelectedPath });
        }

        void Remover()
        {
            var marcados = new List<object>();
            foreach (object o in lista.SelectedItems) marcados.Add(o);
            foreach (object o in marcados) lista.Items.Remove(o);
        }

        void Mostrar(int porcento, string texto)
        {
            if (InvokeRequired) { BeginInvoke(new Action<int, string>(Mostrar), porcento, texto); return; }
            barra.Value = Math.Max(0, Math.Min(100, porcento));
            situacao.Text = texto;
        }

        void Log(string texto)
        {
            if (InvokeRequired) { BeginInvoke(new Action<string>(Log), texto); return; }
            registro.AppendText(texto.Replace("\r\n", "\n").Replace("\n", "\r\n") + "\r\n");
        }

        void Enviar()
        {
            registro.Clear();
            string url = repo.Text.Trim().TrimEnd('/');
            if (!Regex.IsMatch(url, @"^https://github\.com/[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+$"))
            {
                Log("Informe o endereço do repositório, como https://github.com/usuario/projeto");
                return;
            }
            if (lista.Items.Count == 0) { Log("Adicione pelo menos um arquivo."); return; }

            List<Envio.Item> itens;
            try
            {
                var caminhos = new List<string>();
                foreach (object o in lista.Items) caminhos.Add((string)o);
                itens = Envio.Listar(caminhos, pasta.Text);
                if (!Envio.TemIdentidade() && (nome.Length == 0 || email.Length == 0) && !PedirIdentidade()) return;
                Directory.CreateDirectory(Dados);
                File.WriteAllLines(Config, new[] { url, pasta.Text.Trim(), nome, email });
            }
            catch (Exception ex) { Log(ex.Message); return; }

            var segredos = itens.FindAll(i => Envio.PareceSegredo(i.Origem));
            if (segredos.Count > 0)
            {
                string nomes = "";
                for (int n = 0; n < segredos.Count && n < 10; n++) nomes += "\n  " + segredos[n].Destino;
                var r = MessageBox.Show(this,
                    "Estes arquivos parecem conter senhas ou chaves:\n" + nomes +
                    "\n\nSe o repositório for público, qualquer pessoa poderá lê-los. Enviar mesmo assim?",
                    "Atenção", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
                if (r != DialogResult.Yes) return;
            }

            string msg = mensagem.Text.Trim();
            if (msg.Length == 0) msg = "Envio de " + itens.Count + " arquivo(s) em " + DateTime.Now.ToString("dd/MM/yyyy HH:mm");

            Ocupar(true);
            Mostrar(0, "Iniciando...");
            var trabalho = new Thread(delegate()
            {
                bool limpar = false;
                try
                {
                    var envio = new Envio(Log) { Nome = nome, Email = email };
                    envio.Confirmar = r => (bool)Invoke(new Func<bool>(() => ConfirmarEnvio(url, r)));
                    envio.Progresso = Mostrar;
                    var resultado = envio.Enviar(url, itens, msg, Path.Combine(Dados, "repos"));
                    int fora = envio.Ignorados.Count;
                    if (resultado == Envio.Resultado.Cancelado) Log("Envio cancelado. Nada foi alterado no GitHub.");
                    else if (resultado == Envio.Resultado.Enviado)
                        Log(fora == 0 ? "Pronto! Arquivos enviados." : "Enviado em parte: " + fora + " arquivo(s) ficaram de fora.");
                    else
                        Log(fora == 0 ? "Nada a enviar: o GitHub já está com essas versões."
                                      : "Nada foi enviado: " + fora + " arquivo(s) bloqueados pelo .gitignore.");
                    limpar = resultado != Envio.Resultado.Cancelado && fora == 0;
                    if (resultado == Envio.Resultado.Cancelado) Mostrar(0, "Envio cancelado.");
                    if (resultado == Envio.Resultado.Enviado)
                        try { Historico.Registrar(url, envio); }
                        catch (Exception ex) { Log("O envio deu certo, mas o histórico não foi salvo: " + ex.Message); }
                }
                catch (Exception ex) { Log("FALHOU. " + ex.Message); Mostrar(0, "O envio falhou. Veja os detalhes abaixo."); }
                BeginInvoke(new Action(delegate
                {
                    Ocupar(false);
                    if (limpar) { lista.Items.Clear(); mensagem.Clear(); }
                }));
            });
            trabalho.IsBackground = true;
            trabalho.Start();
        }

        bool ConfirmarEnvio(string url, Envio.Resumo r)
        {
            return MessageBox.Show(this, TextoConfirmacao(url, pasta.Text, r), "Confirmar envio",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
        }

        static string TextoConfirmacao(string url, string subpasta, Envio.Resumo r)
        {
            string destino = url.Substring("https://github.com/".Length) + "  (ramo " + r.Ramo + ")";
            string dentro = Envio.NormalizarSubpasta(subpasta).Replace('\\', '/');
            if (dentro.Length > 0) destino += "\nPasta: " + dentro;
            string tamanho = r.Bytes < 1024 * 1024
                ? Math.Max(1, r.Bytes / 1024) + " KB" : (r.Bytes / 1048576.0).ToString("0.0") + " MB";
            string texto = "Destino: " + destino + "\nTamanho total: " + tamanho +
                "\n\nNovos: " + r.Novos.Count + "\nSubstituídos: " + r.Substituidos.Count + "\nSem mudança: " + r.Iguais;
            if (r.Substituidos.Count > 0)
            {
                texto += "\n\nSerão substituídos:";
                for (int i = 0; i < r.Substituidos.Count && i < 10; i++) texto += "\n  " + r.Substituidos[i];
                if (r.Substituidos.Count > 10) texto += "\n  ... e mais " + (r.Substituidos.Count - 10);
            }
            return texto + "\n\nEnviar agora?";
        }

        bool PedirIdentidade()
        {
            using (var d = new Form { Text = "Quem está enviando?", Font = Font, ClientSize = new Size(440, 210),
                FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent,
                MaximizeBox = false, MinimizeBox = false })
            {
                d.SuspendLayout();
                var cn = new TextBox { Left = 12, Top = 36, Width = 416, Text = nome };
                var ce = new TextBox { Left = 12, Top = 96, Width = 416, Text = email };
                var ok = new BotaoRelevo("Continuar", Tema.Azul, Color.White) { Left = 308, Top = 156, Width = 120, Height = 38, DialogResult = DialogResult.OK };
                d.Controls.AddRange(new Control[] {
                    new Label { Text = "Seu nome", Left = 10, Top = 12, AutoSize = true }, cn,
                    new Label { Text = "Seu e-mail (fica visível no histórico do GitHub)", Left = 10, Top = 72, AutoSize = true }, ce, ok });
                d.AcceptButton = ok;
                d.AutoScaleDimensions = new SizeF(96F, 96F);
                d.AutoScaleMode = AutoScaleMode.Dpi;
                d.ResumeLayout(false);
                d.PerformLayout();
                if (d.ShowDialog(this) != DialogResult.OK) return false;
                string n = Regex.Replace(cn.Text, "[\"\\\\<>\r\n]", "").Trim();
                string m = ce.Text.Trim();
                if (n.Length == 0 || !Regex.IsMatch(m, @"^[^@\s""\\<>]+@[^@\s""\\<>]+$"))
                {
                    Log("Informe um nome e um e-mail válidos para continuar.");
                    return false;
                }
                nome = n; email = m;
                return true;
            }
        }

        void Ocupar(bool sim)
        {
            ocupado = sim;
            foreach (Control c in grade.Controls) if (c != registro && c != situacao && c != barra) c.Enabled = !sim;
            enviar.Invalidate();
            enviar.Text = sim ? "Enviando..." : "Enviar para o GitHub";
        }
    }
}
