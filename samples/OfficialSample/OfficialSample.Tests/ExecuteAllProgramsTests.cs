// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Xunit;

namespace OfficialSample.Tests;

public class ExecuteAllProgramsTests
{
    [Fact]
    public async Task ExecuteAllPrograms_ExecuteAllMains_Succeeds()
    {
        var basePath = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
        Assert.NotNull(basePath);

        var exeFiles = Directory.GetFiles(basePath!, "*.dll")
            .Where(f => Regex.IsMatch(Path.GetFileName(f), @"^\d{2}-"))
            .OrderBy(f => f, StringComparer.Ordinal)
            .ToList();

        Assert.True(exeFiles.Count >= 24, $"Expected at least 24 chapter assemblies, found {exeFiles.Count}.");

        var failures = new List<string>();
        int executed = 0;

        foreach (var file in exeFiles)
        {
            try
            {
                var assembly = Assembly.LoadFrom(file);
                var programType = assembly.GetTypes().FirstOrDefault(t => t.Name == "Program");
                if (programType != null)
                {
                    var mainMethod = programType.GetMethod("<Main>$", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)
                                     ?? programType.GetMethod("Main", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);

                    if (mainMethod != null)
                    {
                        var parameters = mainMethod.GetParameters();
                        object? ret = null;
                        if (parameters.Length == 0)
                        {
                            ret = mainMethod.Invoke(null, null);
                        }
                        else if (parameters.Length == 1 && parameters[0].ParameterType == typeof(string[]))
                        {
                            ret = mainMethod.Invoke(null, new object[] { Array.Empty<string>() });
                        }

                        if (ret is Task task)
                        {
                            await task;
                        }

                        executed++;
                    }
                }
            }
            catch (TargetInvocationException tie)
            {
                failures.Add($"{Path.GetFileName(file)}: {tie.InnerException?.GetType().Name}: {tie.InnerException?.Message}");
            }
            catch (Exception ex)
            {
                failures.Add($"{Path.GetFileName(file)}: {ex.GetType().Name}: {ex.Message}");
            }
        }

        Assert.Empty(failures);
        Assert.True(executed >= 24, $"Expected 24 chapter entrypoints to execute cleanly, executed {executed}.");
    }
}
