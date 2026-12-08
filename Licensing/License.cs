using System;

namespace Listok.Licensing;

public record ActivationRequest(string ProductKey, string HardwareId);
public record License(Guid Id, string Product, string HardwareId, string Edition, DateTime IssuedAt, DateTime? ExpiresAt);
public record SignedLicense(string Payload, string Signature);
