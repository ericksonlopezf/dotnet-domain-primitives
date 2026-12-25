// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics;
using System.Threading.Tasks;
using EricksonLopez.DomainPrimitives.Showcase.Domain;

namespace EricksonLopez.DomainPrimitives.Showcase.Levels;

/// <summary>
/// Level 07 - High-Throughput, Zero-Allocation &amp; Span/UTF-8 Hot Paths.
/// </summary>
public sealed class Level07_Scalability : ILevel
{
    public int LevelNumber => 7;
    public string Title => "Zero-Allocation, Span & Scalability";

    public Task RunAsync() => RunCoreAsync();

    public static async Task RunCoreAsync()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("\n================================================================================");
        Console.WriteLine(" LEVEL 07: HIGH-THROUGHPUT, ZERO-ALLOCATION & UTF-8 SPAN PATHS");
        Console.WriteLine("================================================================================");
        Console.ResetColor();

        Console.WriteLine("1. Stack-Allocated UTF-8 & Char Span Parsing/Formatting (0 B Hot Path):");
        ReadOnlySpan<byte> utf8Email = "fastpath@example.com"u8;
        if (CustomerEmail.TryParse(utf8Email, null, out var parsedFromUtf8))
        {
            Span<char> charBuf = stackalloc char[64];
            Span<byte> utf8Buf = stackalloc byte[64];
            parsedFromUtf8.TryFormat(charBuf, out int charsWritten);
            parsedFromUtf8.TryFormat(utf8Buf, out int bytesWritten);
            Console.WriteLine($"   UTF-8 Parse & Format: charsWritten={charsWritten}, bytesWritten={bytesWritten}");
        }

        Console.WriteLine("\n2. RFC 9562 Version 7 Time-Ordered Monotonic StrongIds & TimeProvider Temporal Factories:");
        var t1 = EventStreamId.Create();
        var t2 = EventStreamId.Create(DateTimeOffset.UtcNow.AddMilliseconds(10));
        Console.WriteLine($"   V7 StrongIds ordered: t1 < t2 => {t1 < t2}");

        var auditDate = AuditDate.Create(new DateOnly(2025, 6, 1), TimeProvider.System);
        var reconstituted = AuditDate.Reconstitute(new DateOnly(2020, 1, 1));
        Console.WriteLine($"   DatePrimitive TimeProvider={auditDate}, Reconstitute={reconstituted}");

        Console.WriteLine("\n3. Flat Contiguous Array Memory Allocation Profile:");
        const int iterations = 25_000;
        var sw = Stopwatch.StartNew();
        long initialMemory = GC.GetAllocatedBytesForCurrentThread();

        var ids = GC.AllocateUninitializedArray<CustomerId>(iterations);
        for (int i = 0; i < iterations; i++)
        {
            ids[i] = CustomerId.Create();
        }

        long finalMemory = GC.GetAllocatedBytesForCurrentThread();
        sw.Stop();
        Console.WriteLine($"   Created {iterations:N0} CustomerId structs in {sw.Elapsed.TotalMilliseconds:F2} ms (thread delta: {finalMemory - initialMemory:N0} B)");

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("\n [OK] Level 07 Scalability completed successfully.");
        Console.ResetColor();
        await Task.CompletedTask;
    }
}
