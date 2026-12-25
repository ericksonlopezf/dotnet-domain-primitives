# Level 07 — High-Throughput, Zero-Allocation & UTF-8 Span Paths

> **Executable Source:** [`Level07_Scalability.cs`](../../samples/EricksonLopez.DomainPrimitives.Showcase/Levels/Level07_Scalability.cs)

## 1. Purpose & Invariant
Exercise stack-allocated `ReadOnlySpan<byte>` / `Span<char>` parsing and formatting (`IUtf8SpanParsable`, `ISpanFormattable`, `IUtf8SpanFormattable`), RFC 9562 Version 7 monotonic `[StrongId<Guid>(UuidVersion = UuidVersion.V7)]`, deterministic `TimeProvider` temporal construction, and historical `Reconstitute(...)` hydration.

## 2. Executed Walkthrough
```csharp
using System;
using EricksonLopez.DomainPrimitives.Showcase.Domain;

ReadOnlySpan<byte> utf8Email = "fastpath@example.com"u8;
if (CustomerEmail.TryParse(utf8Email, null, out var parsedFromUtf8))
{
    Span<char> charBuf = stackalloc char[64];
    Span<byte> utf8Buf = stackalloc byte[64];
    parsedFromUtf8.TryFormat(charBuf, out int charsWritten);
    parsedFromUtf8.TryFormat(utf8Buf, out int bytesWritten);
}

var t1 = EventStreamId.Create();
var t2 = EventStreamId.Create(DateTimeOffset.UtcNow.AddMilliseconds(10));
bool monotonic = t1 < t2;

var auditDate = AuditDate.Create(new DateOnly(2025, 6, 1), TimeProvider.System);
var reconstituted = AuditDate.Reconstitute(new DateOnly(2020, 1, 1));
```

---
[Previous: Level 06](level-06-error-handling.md) | [Index](readme.md) | [Next: Level 08 — Custom Extensibility](level-08-customization.md)
