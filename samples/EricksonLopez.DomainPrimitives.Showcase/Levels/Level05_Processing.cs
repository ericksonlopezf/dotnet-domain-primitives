// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using EricksonLopez.DomainPrimitives.Showcase.Domain;

namespace EricksonLopez.DomainPrimitives.Showcase.Levels;

/// <summary>
/// Level 05 - Execution Mechanics, Collection Extensions &amp; Bounded Channel Processing.
/// </summary>
public sealed class Level05_Processing : ILevel
{
    public int LevelNumber => 5;
    public string Title => "Execution Mechanics, Batching & Concurrency";

    public Task RunAsync() => RunCoreAsync();

    public static async Task RunCoreAsync()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("\n================================================================================");
        Console.WriteLine(" LEVEL 05: EXECUTION MECHANICS, COLLECTION EXTENSIONS & CONCURRENCY");
        Console.WriteLine("================================================================================");
        Console.ResetColor();

        Console.WriteLine("1. PrimitiveCollectionExtensions (All 5 Overloads):");
        string[] rawEmails = ["alice@example.com", "BOB@EXAMPLE.COM"];
        List<CustomerEmail> listDefault = rawEmails.ToDomainPrimitiveList<CustomerEmail, string>();
        CustomerEmail[] arrayDefault = rawEmails.ToDomainPrimitiveArray<CustomerEmail, string>();
        List<CustomerEmail> listFactory = rawEmails.ToDomainPrimitiveList(static s => CustomerEmail.Create(s));
        CustomerEmail[] arrayFactory = rawEmails.ToDomainPrimitiveArray(static s => CustomerEmail.Create(s));
        CustomerEmail[] arraySpan = rawEmails.AsSpan().ToDomainPrimitiveArray<CustomerEmail, string>();
        Console.WriteLine($"   List={listDefault.Count}, Array={arrayDefault.Length}, FactoryList={listFactory.Count}, FactoryArray={arrayFactory.Length}, SpanArray={arraySpan.Length}");

        Console.WriteLine("\n2. Bounded Channel Producer/Consumer with Cooperative Cancellation:");
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var channel = Channel.CreateBounded<string>(new BoundedChannelOptions(64) { SingleReader = true, SingleWriter = true });
        var sw = Stopwatch.StartNew();

        Task producer = Task.Run(async () =>
        {
            for (int i = 0; i < 1_000; i++)
            {
                await channel.Writer.WriteAsync($"user.{i}@enterprise.io", cts.Token);
            }
            channel.Writer.Complete();
        }, cts.Token);

        int validCount = 0;
        await foreach (string candidate in channel.Reader.ReadAllAsync(cts.Token))
        {
            if (CustomerEmail.TryCreate(candidate, out _, out _))
            {
                validCount++;
            }
        }
        await producer;
        sw.Stop();

        Console.WriteLine($"   Processed {validCount:N0} emails through Channel<string> in {sw.Elapsed.TotalMilliseconds:F2} ms");

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("\n [OK] Level 05 Processing completed successfully.");
        Console.ResetColor();
    }
}
