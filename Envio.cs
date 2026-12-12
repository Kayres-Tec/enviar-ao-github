// Logica de envio (sem janela): copia os arquivos para um clone local e faz commit + push.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace EnviarGitHub
{
    public class Envio
    {
        public const long LimiteGitHub = 100L * 1024 * 1024;

        readonly Action<string> log;
        public Envio(Action<string> log) { this.log = log; }

        public class Item
        {
            public string Origem;   // caminho no computador
            public string Destino;  // caminho relativo dentro do repositorio
        }

        public enum Resultado { Enviado, SemMudanca, Cancelado }

        // O que o envio vai fazer, para o usuario confirmar.
        public class Resumo
        {
            public string Ramo;
            public long Bytes;
            public List<string> Novos = new List<string>(), Substituidos = new List<string>();
            public int Iguais;
        }

        public Func<Resumo, bool> Confirmar;   // devolve false para cancelar
        public List<string> Ignorados = new List<string>();   // barrados pelo .gitignore
        public Action<int, string> Progresso;   // porcentagem (0 a 100) e o que esta acontecendo
        public Resumo Feito;    // preenchidos quando o envio e concluido
        public string Commit;

        int ultimaParte = -1;
        string ultimoTexto;

        void Avancar(int porcento, string texto)
        {
            if (Progresso == null || (porcento == ultimaParte && texto == ultimoTexto)) return;
            ultimaParte = porcento;
            ultimoTexto = texto;
            Progresso(porcento, texto);
        }

        // Transforma o andamento informado pelo git em uma faixa da barra.
        Action<string> Acompanhar(int de, int ate, string fase, string texto)
        {
            return delegate(string linha)
            {
                Match m = Regex.Match(linha, fase + @" objects:\s+(\d+)%");
                if (!m.Success) return;
                int parte = int.Parse(m.Groups[1].Value);
                Match v = Regex.Match(linha, @"([\d.]+ [KMG]iB) \| ([\d.]+ [KMG]iB/s)");
                Avancar(de + (ate - de) * parte / 100,
                    texto + "..." + (v.Success ? "  ·  " + v.Groups[1].Value + " a " + v.Groups[2].Value : ""));
            };
        }

        public static bool EhUnidadeInteira(string caminho)
        {
            string cheio = Path.GetFullPath(caminho);
            return string.Equals(cheio.TrimEnd('\\'), Path.GetPathRoot(cheio).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase);
        }

        // Expande pastas em arquivos, ignorando .git e node_modules.
        public static List<Item> Listar(IEnumerable<string> caminhos, string subpasta)
        {
            var itens = new List<Item>();
            string baseDestino = NormalizarSubpasta(subpasta);
            foreach (string c in caminhos)
            {
                if (EhUnidadeInteira(c))
                    throw new Exception("Não é possível enviar uma unidade inteira (" + c + "). Escolha arquivos ou pastas.");
                string cheio = Path.GetFullPath(c).TrimEnd('\\');
                if (Directory.Exists(cheio))
                    Percorrer(cheio, Path.Combine(baseDestino, Path.GetFileName(cheio)), itens);
                else if (File.Exists(cheio))
                    itens.Add(new Item { Origem = cheio, Destino = Path.Combine(baseDestino, Path.GetFileName(cheio)) });
                else
                    throw new Exception("Não encontrado: " + c);
            }

            // Dois arquivos com o mesmo destino: um apagaria o outro sem aviso.
            var vistos = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var repetidos = new List<string>();
            foreach (Item i in itens)
            {
                string outro;
                if (!vistos.TryGetValue(i.Destino, out outro)) vistos[i.Destino] = i.Origem;
                else if (!Igual(outro, i.Origem)) repetidos.Add(i.Destino + "\r\n    " + outro + "\r\n    " + i.Origem);
                if (repetidos.Count == 5) break;
            }
            if (repetidos.Count > 0)
                throw new Exception("Há arquivos diferentes com o mesmo nome no mesmo destino. " +
                    "Envie um de cada vez ou renomeie:\r\n  " + string.Join("\r\n  ", repetidos));
            return itens;
        }

        static void Percorrer(string pasta, string destino, List<Item> itens)
        {
            foreach (string f in Directory.GetFiles(pasta))
                itens.Add(new Item { Origem = f, Destino = Path.Combine(destino, Path.GetFileName(f)) });
            foreach (string d in Directory.GetDirectories(pasta))
            {
                string nome = Path.GetFileName(d);
                if (Igual(nome, ".git") || Igual(nome, "node_modules")) continue;
                if ((File.GetAttributes(d) & FileAttributes.ReparsePoint) != 0) continue;
                Percorrer(d, Path.Combine(destino, nome), itens);
            }
        }

        static bool Igual(string a, string b) { return string.Equals(a, b, StringComparison.OrdinalIgnoreCase); }

        public static string NormalizarSubpasta(string s)
        {
            s = (s ?? "").Trim().Replace('/', '\\').Trim('\\');
            foreach (string parte in s.Split('\\'))
                if (parte == ".." || Igual(parte.TrimEnd('.', ' '), ".git") || parte.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                    throw new Exception("Pasta de destino inválida.");
            return s;
        }

        // Arquivos que costumam conter senhas ou chaves.
        public static bool PareceSegredo(string caminho)
        {
            string n = Path.GetFileName(caminho).ToLowerInvariant();
            string e = Path.GetExtension(n);
            return n == ".env" || n.StartsWith(".env.") || n.StartsWith("id_rsa") || n.StartsWith("id_ed25519")
                || n.Contains("credential") || n.Contains("secret") || n.Contains("senha")
                || e == ".pem" || e == ".key" || e == ".pfx" || e == ".p12" || e == ".keystore" || e == ".jks";
        }

        // Usados somente quando o Git do computador ainda nao tem nome e e-mail.
        public string Nome, Email;

        public static bool TemIdentidade()
        {
            string s;
            string casa = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            return Rodar(casa, "config user.name", out s) == 0 && Rodar(casa, "config user.email", out s) == 0;
        }

        public Resultado Enviar(string url, List<Item> itens, string mensagem, string pastaCache)
        {
            foreach (Item i in itens)
                if (new FileInfo(i.Origem).Length > LimiteGitHub)
                    throw new Exception("O GitHub recusa arquivos acima de 100 MB: " + i.Origem);

            string repo = Path.Combine(pastaCache, Hash(url));
            if (!Directory.Exists(Path.Combine(repo, ".git")))
            {
                log("Conectando ao repositório (a primeira vez pode demorar)...");
                Avancar(2, "Conectando ao repositório...");
                Directory.CreateDirectory(pastaCache);
                if (Directory.Exists(repo)) Apagar(repo);
                Git(pastaCache, "clone --progress --depth 1 -c core.symlinks=false -c core.autocrlf=false -c core.longpaths=true -- " + Aspas(url) + " " + Aspas(repo), Acompanhar(2, 15, "Receiving", "Baixando o repositório"));
            }

            log("Atualizando...");
            Avancar(15, "Atualizando...");
            // Refspec explicito: um clone feito com o repositorio vazio nao acompanha os ramos sozinho.
            Git(repo, "fetch --progress --prune origin +refs/heads/*:refs/remotes/origin/*",
                Acompanhar(15, 20, "Receiving", "Atualizando"));
            string ramo = RamoPadrao(repo);
            // O clone e so um cache do app, entao pode ser igualado ao GitHub sem perda.
            if (Tenta(repo, "rev-parse --verify --quiet refs/remotes/origin/" + ramo))
            {
                Git(repo, "checkout --force -B " + Aspas(ramo) + " refs/remotes/origin/" + ramo);
                Git(repo, "clean -fdx");
            }
            else
            {
                if (Git(repo, "for-each-ref refs/remotes/origin").Trim().Length > 0)
                    throw new Exception("Não foi possível identificar o ramo principal do repositório.");
                Git(repo, "symbolic-ref HEAD refs/heads/" + ramo);   // repositorio vazio
                Git(repo, "update-ref -d refs/heads/" + ramo);
                Git(repo, "read-tree --empty");
                Git(repo, "clean -fdx");
            }

            Avancar(20, "Comparando arquivos...");
            Resumo resumo = Comparar(repo, ramo, itens);
            if (Confirmar != null && resumo.Novos.Count + resumo.Substituidos.Count > 0 && !Confirmar(resumo))
                return Resultado.Cancelado;

            log("Copiando " + itens.Count + " arquivo(s)...");
            long copiados = 0;
            var bloco = new byte[1 << 20];
            for (int n = 0; n < itens.Count; n++)
            {
                string alvo = Path.Combine(repo, itens[n].Destino);
                Directory.CreateDirectory(Path.GetDirectoryName(alvo));
                using (var entrada = File.OpenRead(itens[n].Origem))
                using (var saida = File.Create(alvo))
                {
                    int lidos;
                    while ((lidos = entrada.Read(bloco, 0, bloco.Length)) > 0)
                    {
                        saida.Write(bloco, 0, lidos);
                        copiados += lidos;
                        Avancar(25 + (int)(20 * copiados / Math.Max(1, resumo.Bytes)),
                            "Copiando " + (n + 1) + " de " + itens.Count + ": " + Path.GetFileName(alvo));
                    }
                }
            }

            Avancar(45, "Preparando o envio...");
            Git(repo, "add -A");
            string ignorados = Git(repo, "-c core.quotepath=false ls-files --others --ignored --exclude-standard").Trim();
            Ignorados.Clear();
            if (ignorados.Length > 0)
            {
                Ignorados.AddRange(ignorados.Replace("\r", "").Split('\n'));
                log("ATENÇÃO: o .gitignore do repositório deixou de fora:\r\n" + ignorados);
            }
            if (Tenta(repo, "diff --cached --quiet")) { Avancar(100, "Nada a enviar."); return Resultado.SemMudanca; }

            string arquivoMsg = Path.Combine(repo, ".git", "MENSAGEM_APP.txt");
            File.WriteAllText(arquivoMsg, mensagem, new UTF8Encoding(false));
            string quem = string.IsNullOrEmpty(Nome) || string.IsNullOrEmpty(Email) ? ""
                : "-c " + Aspas("user.name=" + Nome) + " -c " + Aspas("user.email=" + Email) + " ";
            Git(repo, quem + "commit -F " + Aspas(arquivoMsg));

            log("Enviando para o GitHub...");
            Avancar(50, "Enviando para o GitHub...");
            var compactando = Acompanhar(50, 60, "Compressing", "Compactando");
            var enviando = Acompanhar(60, 99, "Writing", "Enviando");
            Git(repo, "push --progress origin HEAD:refs/heads/" + ramo, delegate(string l) { compactando(l); enviando(l); });
            Commit = Git(repo, "rev-parse HEAD").Trim();
            Feito = resumo;
            Avancar(100, "Envio concluído.");
            return Resultado.Enviado;
        }

        static Resumo Comparar(string repo, string ramo, List<Item> itens)
        {
            var r = new Resumo { Ramo = ramo };
            foreach (Item i in itens)
            {
                string alvo = Path.Combine(repo, i.Destino);
                if (Directory.Exists(alvo))
                    throw new Exception("No repositório já existe uma pasta chamada " + i.Destino + ".");
                r.Bytes += new FileInfo(i.Origem).Length;
                if (!File.Exists(alvo)) r.Novos.Add(i.Destino);
                else if (MesmoConteudo(i.Origem, alvo)) r.Iguais++;
                else r.Substituidos.Add(i.Destino);
            }
            return r;
        }

        static bool MesmoConteudo(string a, string b)
        {
            if (new FileInfo(a).Length != new FileInfo(b).Length) return false;
            using (var sha = SHA256.Create())
            using (var x = File.OpenRead(a))
            using (var y = File.OpenRead(b))
                return Convert.ToBase64String(sha.ComputeHash(x)) == Convert.ToBase64String(sha.ComputeHash(y));
        }

        string RamoPadrao(string repo)
        {
            foreach (string linha in Git(repo, "ls-remote --symref origin HEAD").Split('\n'))
                if (linha.StartsWith("ref: refs/heads/"))
                    return linha.Substring("ref: refs/heads/".Length).Split('\t')[0].Trim();
            return "main";
        }

        bool Tenta(string pasta, string args) { string s; return Rodar(pasta, args, out s) == 0; }

        string Git(string pasta, string args, Action<string> andamento = null)
        {
            string saida;
            if (Rodar(pasta, args, out saida, andamento) != 0) throw new Exception("Erro do git:\r\n" + saida.Trim());
            return saida;
        }

        // Em caso de erro, "saida" traz a mensagem do git.
        static int Rodar(string pasta, string args, out string saida, Action<string> andamento = null)
        {
            var info = new ProcessStartInfo("git", args)
            {
                WorkingDirectory = pasta,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            };
            info.EnvironmentVariables["GIT_TERMINAL_PROMPT"] = "0"; // nunca travar esperando teclado
            Process processo;
            try { processo = Process.Start(info); }
            catch (System.ComponentModel.Win32Exception)
            {
                throw new Exception("Git não encontrado. Instale o Git para Windows (https://git-scm.com/download/win) e abra o app novamente.");
            }
            using (var p = processo)
            {
                var erro = new StringBuilder();
                p.ErrorDataReceived += delegate(object s, DataReceivedEventArgs e)
                {
                    if (e.Data == null) return;
                    if (andamento != null) andamento(e.Data);
                    if (!Regex.IsMatch(e.Data, @"objects:\s+\d+%")) erro.AppendLine(e.Data);   // fora da mensagem de erro
                };
                p.BeginErrorReadLine();
                string ok = p.StandardOutput.ReadToEnd();
                p.WaitForExit();
                saida = p.ExitCode == 0 ? ok : erro.ToString() + ok;
                return p.ExitCode;
            }
        }

        static string Aspas(string s) { return "\"" + s + "\""; }

        static string Hash(string s)
        {
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(s.ToLowerInvariant()))).Replace("-", "").Substring(0, 16);
        }

        static void Apagar(string pasta)
        {
            foreach (string f in Directory.GetFiles(pasta, "*", SearchOption.AllDirectories))
                File.SetAttributes(f, FileAttributes.Normal);
            Directory.Delete(pasta, true);
        }
    }
}
