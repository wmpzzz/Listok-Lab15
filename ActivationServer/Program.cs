using System.Security.Cryptography;
using System.Text.Json;
using ActivationServer;
using Listok.Licensing;
using Microsoft.Data.Sqlite;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();
var root = app.Environment.ContentRootPath;
var connectionString = new SqliteConnectionStringBuilder { DataSource = Path.Combine(root, "licenses.db") }.ToString();
var privateKey = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "private.pem"));

using (var db = new SqliteConnection(connectionString))
{
    db.Open();
    using var transaction = db.BeginTransaction();
    using var cmd = db.CreateCommand();
    cmd.Transaction = transaction;
    cmd.CommandText = "CREATE TABLE IF NOT EXISTS ProductKeys (ProductKey TEXT PRIMARY KEY, HardwareId TEXT, SignedLicense TEXT)";
    cmd.ExecuteNonQuery();
    cmd.CommandText = "SELECT COUNT(*) FROM ProductKeys";
    if ((long)cmd.ExecuteScalar()! == 0)
    {
        cmd.CommandText = "INSERT OR IGNORE INTO ProductKeys(ProductKey) VALUES ($key)";
        var key = cmd.Parameters.Add("$key", SqliteType.Text);
        for (int created = 0; created < 10;)
        {
            key.Value = ProductKeyGenerator.Generate();
            created += cmd.ExecuteNonQuery();
        }
    }
    transaction.Commit();
}

app.MapPost("/activate", (ActivationRequest request) =>
{
    if (string.IsNullOrWhiteSpace(request.ProductKey) || string.IsNullOrWhiteSpace(request.HardwareId))
        return Results.BadRequest();

    using var db = new SqliteConnection(connectionString);
    db.Open();
    using var transaction = db.BeginTransaction(deferred: false);
    using var cmd = db.CreateCommand();
    cmd.Transaction = transaction;
    cmd.CommandText = "SELECT HardwareId, SignedLicense FROM ProductKeys WHERE ProductKey = $key";
    cmd.Parameters.AddWithValue("$key", request.ProductKey.Trim().ToUpperInvariant());
    using (var row = cmd.ExecuteReader())
    {
        if (!row.Read()) return Results.NotFound();
        if (!row.IsDBNull(0))
            return row.GetString(0) == request.HardwareId
                ? Results.Content(row.GetString(1), "application/json")
                : Results.Conflict();
    }

    var license = new License(Guid.NewGuid(), "Listok", request.HardwareId, "Professional", DateTime.UtcNow, null);
    byte[] data = JsonSerializer.SerializeToUtf8Bytes(license);
    using var rsa = RSA.Create();
    rsa.ImportFromPem(privateKey);
    byte[] signature = rsa.SignData(data, HashAlgorithmName.SHA256, RSASignaturePadding.Pss);
    string signed = JsonSerializer.Serialize(new SignedLicense(Convert.ToBase64String(data), Convert.ToBase64String(signature)));
    cmd.CommandText = "UPDATE ProductKeys SET HardwareId = $hw, SignedLicense = $license WHERE ProductKey = $key";
    cmd.Parameters.AddWithValue("$hw", request.HardwareId);
    cmd.Parameters.AddWithValue("$license", signed);
    cmd.ExecuteNonQuery();
    transaction.Commit();
    return Results.Content(signed, "application/json");
});

app.Run();
