using System;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Extensibility;

[assembly: AssemblyTitle("Visa2026.OfficeSync")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

namespace Visa2026.OfficeSync
{
    [ComImport]
    [Guid("000C0396-0000-0000-C000-000000000046")]
    [InterfaceType(ComInterfaceType.InterfaceIsIDispatch)]
    public interface IRibbonExtensibility
    {
        [DispId(1)]
        string GetCustomUI(string ribbonId);
    }

    [ComImport]
    [Guid("000C0395-0000-0000-C000-000000000046")]
    [InterfaceType(ComInterfaceType.InterfaceIsIDispatch)]
    public interface IRibbonControl
    {
        [DispId(1)]
        string Id { get; }
    }

    [ComImport]
    [Guid("000C03A7-0000-0000-C000-000000000046")]
    [InterfaceType(ComInterfaceType.InterfaceIsIDispatch)]
    public interface IRibbonUI
    {
        [DispId(1)]
        void Invalidate();

        [DispId(2)]
        void InvalidateControl(string controlId);
    }

    [ComVisible(true)]
    [Guid("C4E8A1D2-6B37-4E55-8F10-2A9D7C6E5B41")]
    [InterfaceType(ComInterfaceType.InterfaceIsDual)]
    public interface IVisaSync
    {
        [DispId(1)]
        void OnSync(IRibbonControl control);

        [DispId(2)]
        void RibbonOnLoad(IRibbonUI ribbon);

        [DispId(3)]
        bool GetSyncVisible(IRibbonControl control);
    }

    /// <summary>
    /// Application add-in. Sync is on the Home tab only while the active file is a
    /// Visa2026 template (sibling <c>.meta.json</c>, or the same name under
    /// <c>%LOCALAPPDATA%\Visa2026\TemplateEdit</c> after Save As / <c>(2)</c> copies).
    /// </summary>
    [ComVisible(true)]
    [Guid("A7C3E1B2-4D58-4F0A-9C21-6B8E5D4A1F30")]
    [ProgId("Visa2026.OfficeSync.Connect")]
    [ClassInterface(ClassInterfaceType.None)]
    public sealed class Connect : IVisaSync, IDTExtensibility2, IRibbonExtensibility
    {
        private const string RibbonXml =
            "<?xml version=\"1.0\" encoding=\"UTF-8\"?>" +
            "<customUI xmlns=\"http://schemas.microsoft.com/office/2009/07/customui\" onLoad=\"RibbonOnLoad\">" +
            "<ribbon><tabs><tab idMso=\"TabHome\">" +
            "<group id=\"Visa2026SyncGroup\" label=\"Visa2026\" insertBeforeMso=\"GroupClipboard\" getVisible=\"GetSyncVisible\">" +
            "<button id=\"Visa2026Sync\" label=\"Sync\" size=\"large\" imageMso=\"FileSave\" " +
            "screentip=\"Sync to Visa2026\" " +
            "supertip=\"Saves this Visa2026 template and publishes it. Hidden for other documents.\" " +
            "getVisible=\"GetSyncVisible\" onAction=\"OnSync\"/>" +
            "</group></tab></tabs></ribbon></customUI>";

        private object _application;
        private IRibbonUI _ribbon;
        private Timer _watch;
        private string _watchedPath;
        private bool _watchedVisible;

        public void OnConnection(object application, ext_ConnectMode connectMode, object addInInst, ref Array custom)
        {
            _application = application;
        }

        public void OnDisconnection(ext_DisconnectMode removeMode, ref Array custom)
        {
            if (_watch != null)
            {
                _watch.Stop();
                _watch.Tick -= OnWatchTick;
                _watch.Dispose();
                _watch = null;
            }

            _ribbon = null;
            _application = null;
        }

        public void OnAddInsUpdate(ref Array custom)
        {
        }

        public void OnStartupComplete(ref Array custom)
        {
        }

        public void OnBeginShutdown(ref Array custom)
        {
        }

        public string GetCustomUI(string ribbonId)
        {
            return RibbonXml;
        }

        public void RibbonOnLoad(IRibbonUI ribbon)
        {
            _ribbon = ribbon;
            if (_watch != null)
                return;

            _watch = new Timer();
            _watch.Interval = 400;
            _watch.Tick += OnWatchTick;
            _watch.Start();
        }

        public bool GetSyncVisible(IRibbonControl control)
        {
            return IsVisaTemplate(ActivePath());
        }

        public void OnSync(IRibbonControl control)
        {
            try
            {
                var path = SaveAndGetPath();
                if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                {
                    Show("Save the file, or open it with Edit template in Visa2026.");
                    return;
                }

                var metaPath = TryResolveMetaPath(path);
                if (string.IsNullOrWhiteSpace(metaPath) || !File.Exists(metaPath))
                {
                    Show("This file was not opened from Visa2026. Use Edit template, then Sync.");
                    return;
                }

                var meta = File.ReadAllText(metaPath);
                var templateId = JsonString(meta, "templateId");
                // ribbon-host.json is rewritten on every Edit template click.
                // A per-file meta can still name the PC that first exported it.
                // Prefer the TemplateEdit host when meta came from there (Save As copies).
                var host = ReadHost(Path.GetDirectoryName(metaPath));
                var server = host.Server;
                var token = host.Token;
                if (string.IsNullOrWhiteSpace(server))
                    server = JsonString(meta, "serverBase");
                if (string.IsNullOrWhiteSpace(token))
                    token = JsonString(meta, "ribbonToken");

                if (string.IsNullOrWhiteSpace(templateId) || string.IsNullOrWhiteSpace(server) || string.IsNullOrWhiteSpace(token))
                {
                    Show("Click Edit template in Visa2026 once. After that, Sync works for every template in this folder.");
                    return;
                }

                if (!Allowed(server))
                {
                    Show("Visa2026 address is not allowed.");
                    return;
                }

                byte[] bytes;
                using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    bytes = new byte[stream.Length];
                    stream.Read(bytes, 0, bytes.Length);
                }

                var url = server.TrimEnd('/') + "/api/user-report-templates/staging/ribbon-sync";
                using (var client = new HttpClient())
                using (var form = new MultipartFormDataContent())
                {
                    client.Timeout = TimeSpan.FromMinutes(2);
                    client.DefaultRequestHeaders.TryAddWithoutValidation("X-Visa2026-Ribbon-Token", token);
                    form.Add(new StringContent(templateId), "templateId");
                    var file = new ByteArrayContent(bytes);
                    file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
                    form.Add(file, "file", Path.GetFileName(path));
                    var response = client.PostAsync(url, form).Result;
                    var body = response.Content.ReadAsStringAsync().Result;
                    if (!response.IsSuccessStatusCode)
                    {
                        Show("Sync failed (" + (int)response.StatusCode + ").");
                        return;
                    }

                    if (body.IndexOf("Failed", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        Show("Sync failed. " + JsonString(body, "errorMessage"));
                        return;
                    }

                    Show("Synced to Visa2026.");
                }
            }
            catch (Exception ex)
            {
                var inner = ex;
                while (inner.InnerException != null && inner is AggregateException)
                    inner = inner.InnerException;
                Show(inner.Message);
            }
        }

        private void OnWatchTick(object sender, EventArgs e)
        {
            var path = ActivePath();
            var visible = IsVisaTemplate(path);
            if (string.Equals(path, _watchedPath, StringComparison.OrdinalIgnoreCase) && visible == _watchedVisible)
                return;

            _watchedPath = path;
            _watchedVisible = visible;
            try
            {
                if (_ribbon != null)
                    _ribbon.Invalidate();
            }
            catch (Exception)
            {
            }
        }

        private static bool IsVisaTemplate(string path)
        {
            try
            {
                return !string.IsNullOrWhiteSpace(TryResolveMetaPath(path));
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// Sibling <c>.meta.json</c>, or the Edit-template sandbox copy (including Word
        /// <c>Name (2).docx</c> Save As files that lost their meta).
        /// </summary>
        private static string TryResolveMetaPath(string documentPath)
        {
            if (string.IsNullOrWhiteSpace(documentPath))
                return null;

            var beside = documentPath + ".meta.json";
            if (File.Exists(beside))
                return beside;

            var fileName = Path.GetFileName(documentPath);
            if (string.IsNullOrWhiteSpace(fileName))
                return null;

            var sandbox = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Visa2026",
                "TemplateEdit");
            if (!Directory.Exists(sandbox))
                return null;

            var sameName = Path.Combine(sandbox, fileName + ".meta.json");
            if (File.Exists(sameName))
                return sameName;

            var stem = Path.GetFileNameWithoutExtension(fileName);
            var ext = Path.GetExtension(fileName);
            if (string.IsNullOrWhiteSpace(stem))
                return null;

            // Word Save As: "Cakylyk Almak case header (2).docx" → sandbox meta for the original.
            var stripped = Regex.Replace(stem, @"\s*\(\d+\)$", string.Empty).Trim();
            if (stripped.Length == 0 || string.Equals(stripped, stem, StringComparison.Ordinal))
                return null;

            var originalMeta = Path.Combine(sandbox, stripped + ext + ".meta.json");
            return File.Exists(originalMeta) ? originalMeta : null;
        }

        private string ActivePath()
        {
            try
            {
                if (_application == null)
                    return null;

                var app = (dynamic)_application;
                string name = app.Name;
                dynamic item = name != null && name.IndexOf("Excel", StringComparison.OrdinalIgnoreCase) >= 0
                    ? app.ActiveWorkbook
                    : app.ActiveDocument;
                if (item == null)
                    return null;

                string fullName = item.FullName;
                if (string.IsNullOrWhiteSpace(fullName)
                    || (fullName.IndexOf("\\", StringComparison.Ordinal) < 0 && fullName.IndexOf("/", StringComparison.Ordinal) < 0))
                    return null;

                return fullName;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private string SaveAndGetPath()
        {
            if (_application == null)
                return null;

            var app = (dynamic)_application;
            string name = app.Name;
            if (name != null && name.IndexOf("Excel", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                dynamic book = app.ActiveWorkbook;
                if (book == null)
                    return null;
                string fullName = book.FullName;
                if (string.IsNullOrWhiteSpace(fullName) || fullName.IndexOf("\\", StringComparison.Ordinal) < 0)
                    return null;
                book.Save();
                return book.FullName;
            }

            dynamic document = app.ActiveDocument;
            if (document == null)
                return null;
            string path = document.FullName;
            if (string.IsNullOrWhiteSpace(path) || path.IndexOf("\\", StringComparison.Ordinal) < 0)
                return null;
            document.Save();
            return document.FullName;
        }

        private static HostFile ReadHost(string folder)
        {
            var local = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Visa2026",
                "TemplateEdit",
                "ribbon-host.json");
            var beside = string.IsNullOrWhiteSpace(folder) ? null : Path.Combine(folder, "ribbon-host.json");
            var path = beside != null && File.Exists(beside) ? beside : local;
            if (!File.Exists(path))
                return new HostFile();

            var json = File.ReadAllText(path);
            return new HostFile
            {
                Server = JsonString(json, "serverBase"),
                Token = JsonString(json, "ribbonToken")
            };
        }

        private static string JsonString(string json, string name)
        {
            if (string.IsNullOrEmpty(json) || string.IsNullOrEmpty(name))
                return null;

            var match = Regex.Match(
                json,
                "\"" + Regex.Escape(name) + "\"\\s*:\\s*\"([^\"]*)\"",
                RegexOptions.IgnoreCase);
            return match.Success ? match.Groups[1].Value.Replace("\\/", "/") : null;
        }

        private static bool Allowed(string server)
        {
            Uri uri;
            if (!Uri.TryCreate(server, UriKind.Absolute, out uri))
                return false;
            if (string.Equals(uri.Scheme, "https", StringComparison.OrdinalIgnoreCase))
                return true;
            if (!string.Equals(uri.Scheme, "http", StringComparison.OrdinalIgnoreCase))
                return false;
            if (string.Equals(uri.Host, "localhost", StringComparison.OrdinalIgnoreCase) || uri.Host == "127.0.0.1")
                return true;
            System.Net.IPAddress ip;
            if (!System.Net.IPAddress.TryParse(uri.Host, out ip))
                return false;
            var bytes = ip.GetAddressBytes();
            if (bytes.Length != 4)
                return false;
            if (bytes[0] == 10)
                return true;
            if (bytes[0] == 192 && bytes[1] == 168)
                return true;
            return bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31;
        }

        private static void Show(string message)
        {
            MessageBox.Show(message, "Visa2026", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private sealed class HostFile
        {
            public string Server;
            public string Token;
        }
    }
}
