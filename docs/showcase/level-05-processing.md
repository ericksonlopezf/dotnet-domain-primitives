# Level 05 — Execution Mechanics, Collection Extensions & Concurrency

> **Executable Source:** [`Level05_Processing.cs`](../../samples/EricksonLopez.DomainPrimitives.Showcase/Levels/Level05_Processing.cs)

## 1. Purpose & Invariant
Demonstrate bulk conversion through all 5 `PrimitiveCollectionExtensions` overloads (enumerable list/array, projection factory list/array, and `ReadOnlySpan<TValue>` array) paired with lock-free producer/consumer processing over a bounded `Channel<string>` with cooperative `CancellationToken` propagation.

## 2. Executed Walkthrough
```csharp
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Channels;
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Showcase.Domain;

string[] rawEmails = ["alice@example.com", "BOB@EXAMPLE.COM"];

List<CustomerEmail> listDefault = rawEmails.ToDomainPrimitiveList<CustomerEmail, string>();
CustomerEmail[] arrayDefault = rawEmails.ToDomainPrimitiveArray<CustomerEmail, string>();
List<CustomerEmail> listFactory = rawEmails.ToDomainPrimitiveList(static s => CustomerEmail.Create(s));
CustomerEmail[] arrayFactory = rawEmails.ToDomainPrimitiveArray(static s => CustomerEmail.Create(s));
CustomerEmail[] arraySpan = rawEmails.AsSpan().ToDomainPrimitiveArray<CustomerEmail, string>();
```

---
[Previous: Level 04](level-04-advanced-integration.md) | [Index](readme.md) | [Next: Level 06 — Fault Models & Error Handling](level-06-error-handling.md)
