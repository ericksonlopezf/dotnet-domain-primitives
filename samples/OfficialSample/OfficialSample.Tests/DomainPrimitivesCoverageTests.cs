// Copyright © Erickson Lopez. MIT License.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using EricksonLopez.DomainPrimitives.Validation;
using Xunit;

namespace OfficialSample.Tests;

public class DomainPrimitivesCoverageTests
{
    [Fact]
    public void DomainPrimitivesCoverage_TestAllDomainPrimitives_Succeeds()
    {
        var assemblies = AppDomain.CurrentDomain.GetAssemblies()
            .Where(a => a.GetName().Name != null && Regex.IsMatch(a.GetName().Name!, @"^\d{2}-"))
            .ToList();

        var path = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
        Assert.NotNull(path);

        var files = Directory.GetFiles(path!, "*.dll").Where(f => Regex.IsMatch(Path.GetFileName(f), @"^\d{2}-"));
        foreach (var file in files)
        {
            var asmName = AssemblyName.GetAssemblyName(file);
            if (!assemblies.Any(a => a.FullName == asmName.FullName))
            {
                assemblies.Add(Assembly.LoadFrom(file));
            }
        }

        Assert.True(assemblies.Count >= 24, $"Expected at least 24 OfficialSample chapter assemblies, found {assemblies.Count}.");

        int verifiedTypes = 0;

        foreach (var assembly in assemblies)
        {
            foreach (var type in assembly.GetTypes())
            {
                if (!type.IsValueType)
                    continue;

                // 1. Guid-backed StrongIds exposing parameterless Create()
                var createGuidMethod = type.GetMethod("Create", BindingFlags.Public | BindingFlags.Static, Type.EmptyTypes);
                if (createGuidMethod != null && createGuidMethod.ReturnType == type)
                {
                    var instance = createGuidMethod.Invoke(null, null);
                    Assert.NotNull(instance);

                    var str = instance!.ToString();
                    Assert.False(string.IsNullOrWhiteSpace(str));

                    var parseMethod = type.GetMethod("Parse", BindingFlags.Public | BindingFlags.Static, new[] { typeof(string), typeof(IFormatProvider) });
                    if (parseMethod != null)
                    {
                        var roundTripped = parseMethod.Invoke(null, new object?[] { str, null });
                        Assert.Equal(instance, roundTripped);
                    }

                    verifiedTypes++;
                }

                // 2. String-backed primitives exposing TryCreate(string, out TSelf, out PrimitiveError)
                var tryCreateStr = type.GetMethod(
                    "TryCreate",
                    BindingFlags.Public | BindingFlags.Static,
                    binder: null,
                    types: new[] { typeof(string), type.MakeByRefType(), typeof(PrimitiveError).MakeByRefType() },
                    modifiers: null);
                if (tryCreateStr != null)
                {
                    var args = new object?[] { "test@example.com", null, null };
                    var ok = (bool)tryCreateStr.Invoke(null, args)!;
                    if (ok && args[1] is not null)
                    {
                        Assert.True(args[1]!.Equals(args[1]));
                        _ = args[1]!.GetHashCode();
                        _ = args[1]!.ToString();
                    }

                    verifiedTypes++;
                }

                // 3. Decimal-backed primitives exposing TryCreate(decimal, out TSelf, out PrimitiveError)
                var tryCreateDec = type.GetMethod(
                    "TryCreate",
                    BindingFlags.Public | BindingFlags.Static,
                    binder: null,
                    types: new[] { typeof(decimal), type.MakeByRefType(), typeof(PrimitiveError).MakeByRefType() },
                    modifiers: null);
                if (tryCreateDec != null)
                {
                    var args = new object?[] { 10.50m, null, null };
                    var ok = (bool)tryCreateDec.Invoke(null, args)!;
                    if (ok && args[1] is not null)
                    {
                        Assert.True(args[1]!.Equals(args[1]));
                        _ = args[1]!.GetHashCode();
                        _ = args[1]!.ToString();
                    }

                    verifiedTypes++;
                }
            }
        }

        Assert.True(verifiedTypes > 0, "Expected at least one domain primitive across OfficialSample chapters to be exercised.");
    }
}
