using System;
using System.IO;
using System.Management;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Windows;
using Listok.Licensing;
using Microsoft.VisualBasic;

namespace Listok;

public partial class MainWindow
{
    private static readonly HttpClient Client = new() { Timeout = TimeSpan.FromSeconds(10) };
    private static readonly string LicenseFile = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Listok", "license.json");
    private bool professional;

    private static string GetHardwareId()
    {
        using var searcher = new ManagementObjectSearcher("SELECT SerialNumber FROM Win32_BaseBoard");
        using var boards = searcher.Get();
        foreach (ManagementObject board in boards)
        {
            using (board)
            {
                string? serial = board["SerialNumber"]?.ToString()?.Trim();
                if (string.IsNullOrEmpty(serial) || serial.Equals("Default string", StringComparison.OrdinalIgnoreCase)
                    || serial.Equals("To be filled by O.E.M.", StringComparison.OrdinalIgnoreCase)) continue;
                return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(serial)));
            }
        }
        throw new InvalidOperationException("Не удалось получить серийный номер системной платы.");
    }

    private static bool Valid(SignedLicense? signed, string hardwareId)
    {
        if (string.IsNullOrEmpty(signed?.Payload) || string.IsNullOrEmpty(signed.Signature)) return false;
        using var key = typeof(MainWindow).Assembly.GetManifestResourceStream("Listok.public.pem")!;
        using var reader = new StreamReader(key);
        using var rsa = RSA.Create();
        rsa.ImportFromPem(reader.ReadToEnd());
        var data = Convert.FromBase64String(signed.Payload);
        if (!rsa.VerifyData(data, Convert.FromBase64String(signed.Signature),
                HashAlgorithmName.SHA256, RSASignaturePadding.Pss)) return false;
        var license = JsonSerializer.Deserialize<License>(data);
        return license is { Product: "Listok", Edition: "Professional" } && license.Id != Guid.Empty
            && license.HardwareId == hardwareId && (license.ExpiresAt == null || license.ExpiresAt > DateTime.UtcNow);
    }

    private void LoadLicense()
    {
        try
        {
            professional = File.Exists(LicenseFile) &&
                Valid(JsonSerializer.Deserialize<SignedLicense>(File.ReadAllText(LicenseFile)), GetHardwareId());
        }
        catch (Exception) { professional = false; }
        UpdateEdition();
    }

    private void UpdateEdition()
    {
        FontBox.IsEnabled = professional;
        System.Windows.Input.CommandManager.InvalidateRequerySuggested();
        ActivationButton.Content = professional ? "Professional" : "Активировать Pro";
        ActivationButton.IsEnabled = !professional;
        RefreshStatus();
    }

    private async void Activate(object sender, RoutedEventArgs e)
    {
        string key = Interaction.InputBox("Введите ключ в формате XXXX-XXXX-XXXX", "Активация Listok").Trim();
        if (key.Length == 0) return;
        ActivationButton.IsEnabled = false;
        try
        {
            string hardwareId = GetHardwareId();
            using var response = await Client.PostAsJsonAsync("http://localhost:5185/activate",
                new ActivationRequest(key, hardwareId));
            if (response.StatusCode == HttpStatusCode.Conflict)
                throw new InvalidOperationException("Ключ уже привязан к другому компьютеру.");
            if (response.StatusCode == HttpStatusCode.NotFound)
                throw new InvalidOperationException("Ключ продукта не найден.");
            response.EnsureSuccessStatusCode();
            var signed = await response.Content.ReadFromJsonAsync<SignedLicense>();
            if (!Valid(signed, hardwareId)) throw new InvalidDataException("Проверка лицензии не пройдена.");
            string directory = Path.GetDirectoryName(LicenseFile)!;
            Directory.CreateDirectory(directory);
            string temp = Path.Combine(directory, Path.GetRandomFileName());
            try
            {
                File.WriteAllText(temp, JsonSerializer.Serialize(signed));
                File.Move(temp, LicenseFile, true);
            }
            finally { File.Delete(temp); }
            professional = true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Не удалось активировать Listok", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        finally { UpdateEdition(); }
    }
}
