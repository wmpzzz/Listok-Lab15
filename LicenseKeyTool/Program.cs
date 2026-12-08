using System.Security.Cryptography;
using System.Text;

if (args.Length != 1 || string.IsNullOrWhiteSpace(args[0]))
{
    Console.Error.WriteLine("В Visual Studio выберите профиль «Listok + сервер». LicenseKeyTool запускается автоматически при сборке.");
    Environment.ExitCode = 1;
    return;
}

string root = Path.GetFullPath(args[0]);
string privateFile = Path.Combine(root, "ActivationServer", "private.pem");
string publicFile = Path.Combine(root, "Licensing", "public.generated.pem");
string lockId = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(root.ToUpperInvariant())));
using var gate = new Mutex(false, "ListokKeys-" + lockId);
try { gate.WaitOne(); }
catch (AbandonedMutexException) { }
try
{
    using var rsa = RSA.Create(3072);
    if (File.Exists(privateFile))
        rsa.ImportFromPem(File.ReadAllText(privateFile));
    else
        WritePem(privateFile, rsa.ExportPkcs8PrivateKeyPem());

    string publicKey = rsa.ExportSubjectPublicKeyInfoPem();
    if (!File.Exists(publicFile) || File.ReadAllText(publicFile) != publicKey)
        WritePem(publicFile, publicKey);
}
finally { gate.ReleaseMutex(); }

static void WritePem(string path, string value)
{
    string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
    try
    {
        File.WriteAllText(temp, value);
        File.Move(temp, path, true);
    }
    finally { File.Delete(temp); }
}
