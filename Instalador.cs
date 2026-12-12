// Instalador: um unico arquivo que carrega o app dentro dele. Nao precisa de administrador.
using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using Microsoft.Win32;

namespace EnviarGitHub
{
    static class Instalador
    {
        const string Nome = "Enviar ao GitHub";
        const string Chave = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\EnviarGitHub";
        const string PaginaGit = "https://git-scm.com/download/win";
        static readonly string Versao = Application.ProductVersion.Substring(0, 5);

        static readonly string Destino = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Programs\EnviarGitHub");

        [STAThread]
        static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            try
            {
                if (args.Length > 0 && args[0] == "/desinstalar") Desinstalar();
                else Instalar();
            }
            catch (Exception ex) { Avisar("Não foi possível concluir:\n\n" + ex.Message, MessageBoxIcon.Error); }
        }

        static void Instalar()
        {
            if (!Perguntar("Instalar o " + Nome + " " + Versao + " (Kayres-Tec & D) neste computador?\n\n" +
                           "Ao instalar, você aceita a licença MIT. O app não coleta dados.")) return;

            Copiar(Destino);
            Atalho(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), Destino);
            Atalho(Environment.GetFolderPath(Environment.SpecialFolder.Programs), Destino);

            using (var k = Registry.CurrentUser.CreateSubKey(Chave))
            {
                k.SetValue("DisplayName", Nome);
                k.SetValue("DisplayVersion", Versao);
                k.SetValue("Publisher", "Kayres-Tec & D");
                k.SetValue("InstallLocation", Destino);
                k.SetValue("DisplayIcon", Path.Combine(Destino, "EnviarGitHub.exe"));
                k.SetValue("UninstallString", "\"" + Path.Combine(Destino, "Desinstalar.exe") + "\" /desinstalar");
                k.SetValue("NoModify", 1);
                k.SetValue("NoRepair", 1);
            }

            if (TemGit())
                Avisar("Instalado! Use o atalho \"" + Nome + "\" na área de trabalho.", MessageBoxIcon.Information);
            else if (Perguntar("Instalado, mas falta o Git para Windows, que o app usa para enviar.\n\n" +
                               "Abrir a página oficial para baixar o Git agora?"))
                Process.Start(PaginaGit);
        }

        static void Copiar(string destino)
        {
            Directory.CreateDirectory(destino);
            using (var origem = Assembly.GetExecutingAssembly().GetManifestResourceStream("app.exe"))
            using (var arquivo = File.Create(Path.Combine(destino, "EnviarGitHub.exe")))
                origem.CopyTo(arquivo);
            File.Copy(Application.ExecutablePath, Path.Combine(destino, "Desinstalar.exe"), true);
        }

        static void Atalho(string pasta, string destino)
        {
            Type tipo = Type.GetTypeFromProgID("WScript.Shell");
            object shell = Activator.CreateInstance(tipo);
            object atalho = tipo.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell,
                new object[] { Path.Combine(pasta, Nome + ".lnk") });
            Type t = atalho.GetType();
            t.InvokeMember("TargetPath", BindingFlags.SetProperty, null, atalho, new object[] { Path.Combine(destino, "EnviarGitHub.exe") });
            t.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, atalho, new object[] { destino });
            t.InvokeMember("Save", BindingFlags.InvokeMethod, null, atalho, null);
        }

        static bool TemGit()
        {
            try
            {
                using (var p = Process.Start(new ProcessStartInfo("git", "--version") { UseShellExecute = false, CreateNoWindow = true }))
                {
                    p.WaitForExit();
                    return p.ExitCode == 0;
                }
            }
            catch (System.ComponentModel.Win32Exception) { return false; }
        }

        static void Desinstalar()
        {
            if (!Perguntar("Remover o " + Nome + " deste computador?")) return;

            string app = Path.Combine(Destino, "EnviarGitHub.exe");
            if (File.Exists(app) && !Apagar(app))
                throw new Exception("Feche o " + Nome + " e tente novamente.");

            string sobras = "";
            foreach (var pasta in new[] { Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.Programs })
            {
                string atalho = Path.Combine(Environment.GetFolderPath(pasta), Nome + ".lnk");
                if (!Apagar(atalho)) sobras += "\n" + atalho;
            }
            Registry.CurrentUser.DeleteSubKey(Chave, false);

            // Dados do usuario: so apaga se ele pedir.
            string dados = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "EnviarGitHub");
            if (Directory.Exists(dados) && MessageBox.Show(
                    "Apagar também suas configurações e a cópia local dos repositórios usados?\n\n" + dados +
                    "\n\nNada é apagado no GitHub.", Nome, MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                    MessageBoxDefaultButton.Button2) == DialogResult.Yes)
            {
                foreach (string f in Directory.GetFiles(dados, "*", SearchOption.AllDirectories))
                    File.SetAttributes(f, FileAttributes.Normal);
                Directory.Delete(dados, true);
            }
            Avisar(sobras.Length == 0 ? "Removido." : "Removido. Apague manualmente estes atalhos, que estavam em uso:" + sobras,
                MessageBoxIcon.Information);

            // O desinstalador nao pode apagar a si mesmo enquanto roda. Remove a pasta so se ficar vazia.
            string eu = Path.Combine(Destino, "Desinstalar.exe");
            Process.Start(new ProcessStartInfo("cmd.exe",
                "/c ping -n 3 127.0.0.1 >nul & del \"" + eu + "\" & rmdir \"" + Destino + "\"")
                { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Path.GetTempPath() });
        }

        // Antivirus e OneDrive podem segurar um arquivo por alguns segundos.
        static bool Apagar(string arquivo)
        {
            for (int i = 0; i < 20; i++)
            {
                try { File.Delete(arquivo); return true; }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
                System.Threading.Thread.Sleep(500);
            }
            return false;
        }

        static bool Perguntar(string texto)
        {
            return MessageBox.Show(texto, Nome, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
        }

        static void Avisar(string texto, MessageBoxIcon icone)
        {
            MessageBox.Show(texto, Nome, MessageBoxButtons.OK, icone);
        }
    }
}
