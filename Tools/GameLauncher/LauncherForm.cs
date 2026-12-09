using System.Diagnostics;
using System.Net.Http;
using GameLauncher.Core;

namespace GameLauncher;

internal sealed class LauncherForm : Form
{
    private const string GameExecutable = "Salen_Mesitas.exe";
    private const string GameProcessName = "Salen_Mesitas";
    private readonly string _dataDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SalenMesitas");
    private readonly TextBox _manifestUrl = new() { Dock = DockStyle.Fill, Text = LauncherSettings.DefaultManifestUrl };
    private readonly Label _status = new() { AutoSize = true, Text = "Se comprobará la última versión publicada en GitHub Releases." };
    private readonly ProgressBar _progress = new() { Dock = DockStyle.Fill, Minimum = 0, Maximum = 100 };
    private readonly Button _checkButton = new() { Text = "Comprobar, actualizar y jugar", AutoSize = true };
    private readonly Button _playButton = new() { Text = "Jugar sin conexión", AutoSize = true };
    private readonly Button _saveButton = new() { Text = "Guardar URL", AutoSize = true };
    private readonly HttpClient _httpClient = new() { Timeout = TimeSpan.FromMinutes(20) };
    private CancellationTokenSource? _operationCancellation;
    private bool _closeWhenOperationEnds;
    private bool _allowClosing;

    public LauncherForm()
    {
        Text = "Salen Mesitas — Launcher";
        MinimumSize = new Size(620, 250);
        StartPosition = FormStartPosition.CenterScreen;
        BuildLayout();
        LoadSettings();

        _saveButton.Click += (_, _) => SaveSettings();
        _checkButton.Click += async (_, _) => await CheckUpdateAndLaunchAsync();
        _playButton.Click += (_, _) => LaunchInstalledGame();
        FormClosed += (_, _) => _httpClient.Dispose();
        FormClosing += HandleFormClosing;
    }

    private string InstallDirectory => Path.Combine(_dataDirectory, "Game");

    private string SettingsPath => Path.Combine(_dataDirectory, "launcher-settings.json");

    private string DownloadDirectory => Path.Combine(_dataDirectory, "Downloads");

    private void BuildLayout()
    {
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(18),
            ColumnCount = 2,
            RowCount = 5,
            AutoSize = true
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.Controls.Add(new Label { Text = "Manifiesto de Releases:", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 0);
        layout.Controls.Add(_manifestUrl, 1, 0);
        layout.Controls.Add(_saveButton, 1, 1);
        layout.Controls.Add(_status, 0, 2);
        layout.SetColumnSpan(_status, 2);
        layout.Controls.Add(_progress, 0, 3);
        layout.SetColumnSpan(_progress, 2);

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
        buttons.Controls.Add(_checkButton);
        buttons.Controls.Add(_playButton);
        layout.Controls.Add(buttons, 0, 4);
        layout.SetColumnSpan(buttons, 2);
        Controls.Add(layout);
    }

    private void LoadSettings()
    {
        try
        {
            var settings = LauncherSettingsStore.Load(SettingsPath);
            _manifestUrl.Text = string.IsNullOrWhiteSpace(settings.ManifestUrl)
                ? LauncherSettings.DefaultManifestUrl
                : settings.ManifestUrl;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            SetStatus($"No se pudo leer la configuración: {exception.Message}");
        }
    }

    private void SaveSettings()
    {
        try
        {
            LauncherSettingsStore.Save(SettingsPath, new LauncherSettings { ManifestUrl = _manifestUrl.Text.Trim() });
            SetStatus("URL guardada. Debe ser un manifiesto público accesible por HTTPS.");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            SetStatus($"No se pudo guardar la configuración: {exception.Message}");
        }
    }

    private async Task CheckUpdateAndLaunchAsync()
    {
        if (!Uri.TryCreate(_manifestUrl.Text.Trim(), UriKind.Absolute, out var manifestUri))
        {
            SetStatus("Introduce la URL HTTPS pública del manifiesto.");
            return;
        }

        SetButtonsEnabled(false);
        _progress.Value = 0;
        using var cancellation = new CancellationTokenSource();
        _operationCancellation = cancellation;
        try
        {
            SaveSettings();
            SetStatus("Consultando la versión publicada…");
            var client = new ReleaseManifestClient(_httpClient);
            var manifest = await client.GetManifestAsync(manifestUri, cancellation.Token);
            var latestVersion = ReleaseManifestValidator.Validate(manifest, manifestUri);
            var installedVersion = ReadInstalledVersion();
            if (installedVersion is not null && installedVersion >= latestVersion)
            {
                SetStatus($"Ya tienes la versión {installedVersion}. Iniciando el juego…");
                LaunchInstalledGame();
                return;
            }

            if (IsGameRunning())
            {
                SetStatus("Cierra el juego antes de instalar una actualización.");
                return;
            }

            var notes = string.IsNullOrWhiteSpace(manifest.ReleaseNotes) ? string.Empty : $"\n\n{manifest.ReleaseNotes}";
            var prompt = $"¿Descargar e instalar la versión {manifest.Version}?{notes}";
            if (MessageBox.Show(prompt, "Actualización disponible", MessageBoxButtons.YesNo, MessageBoxIcon.Information) != DialogResult.Yes)
            {
                if (File.Exists(Path.Combine(InstallDirectory, GameExecutable)))
                    LaunchInstalledGame();
                return;
            }

            SetStatus("Descargando y verificando el paquete…");
            var progress = new Progress<double>(value => _progress.Value = Math.Clamp((int)(value * 100), 0, 100));
            var packagePath = await client.DownloadPackageAsync(manifest, manifestUri, DownloadDirectory, progress, cancellation.Token);
            try
            {
                if (IsGameRunning())
                    throw new InvalidOperationException("El juego se inició durante la descarga. Ciérralo y vuelve a intentar.");
                SetStatus("Instalando la versión validada…");
                await new GameInstallService().InstallAsync(packagePath, InstallDirectory, manifest, GameExecutable, manifestUri, cancellation.Token);
            }
            finally
            {
                TryDeletePackage(packagePath);
            }

            SetStatus($"Versión {manifest.Version} instalada. Iniciando el juego…");
            LaunchInstalledGame();
        }
        catch (OperationCanceledException) when (_closeWhenOperationEnds)
        {
            SetStatus("Actualización cancelada.");
        }
        catch (Exception exception) when (exception is HttpRequestException or IOException or InvalidDataException or UnauthorizedAccessException or InvalidOperationException or System.Text.Json.JsonException or OperationCanceledException)
        {
            SetStatus($"No se pudo completar la actualización: {exception.Message}");
            MessageBox.Show(exception.Message, "Error de actualización", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            _operationCancellation = null;
            if (_closeWhenOperationEnds && !IsDisposed)
            {
                _allowClosing = true;
                Close();
            }
            else if (!IsDisposed)
                SetButtonsEnabled(true);
        }
    }

    private Version? ReadInstalledVersion()
    {
        var versionPath = Path.Combine(InstallDirectory, ".launcher-version");
        return File.Exists(versionPath) && Version.TryParse(File.ReadAllText(versionPath), out var version) ? version : null;
    }

    private bool IsGameRunning()
    {
        return GameProcessDetector.IsRunning(GameProcessName);
    }

    private void LaunchInstalledGame()
    {
        var executable = Path.Combine(InstallDirectory, GameExecutable);
        if (!File.Exists(executable))
        {
            SetStatus("El juego aún no está instalado. Configura el manifiesto y pulsa Comprobar.");
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo(executable) { WorkingDirectory = InstallDirectory, UseShellExecute = true });
            _allowClosing = true;
            Close();
        }
        catch (System.ComponentModel.Win32Exception exception)
        {
            SetStatus($"No se pudo iniciar el juego: {exception.Message}");
        }
    }

    private void SetButtonsEnabled(bool enabled)
    {
        _checkButton.Enabled = enabled;
        _playButton.Enabled = enabled;
        _saveButton.Enabled = enabled;
    }

    private void SetStatus(string text)
    {
        _status.Text = text;
    }

    private void HandleFormClosing(object? sender, FormClosingEventArgs eventArgs)
    {
        if (_operationCancellation is null || _allowClosing)
            return;

        eventArgs.Cancel = true;
        _closeWhenOperationEnds = true;
        SetStatus("Cancelando la actualización antes de cerrar…");
        _operationCancellation.Cancel();
    }

    private static void TryDeletePackage(string path)
    {
        try
        {
            if (File.Exists(path))
                File.Delete(path);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}