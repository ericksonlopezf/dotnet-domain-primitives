// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using AwesomeAssertions;
using Xunit;

namespace EricksonLopez.DomainPrimitives.ArchitectureTests;

public class DependencyRulesTests
{
    private static readonly string[] SatelliteNamespaces =
    [
        "EricksonLopez.DomainPrimitives.EFCore",
        "EricksonLopez.DomainPrimitives.Dapper",
        "EricksonLopez.DomainPrimitives.AspNetCore",
        "EricksonLopez.DomainPrimitives.OpenApi"
    ];

    [Fact]
    public void Abstractions_Should_Not_Depend_On_Implementations_Or_Satellites()
    {
        // Arrange
        var abstractionsAssembly = typeof(EricksonLopez.DomainPrimitives.DatePrimitiveKind).Assembly;

        // Act & Assert
        foreach (var satellite in SatelliteNamespaces)
        {
            AssertDoesNotDependOn(abstractionsAssembly, satellite, $"Abstractions must not depend on {satellite}");
        }
    }

    [Fact]
    public void Core_Should_Not_Depend_On_Infrastructure_Or_Satellites()
    {
        // Arrange
        var coreAssembly = typeof(EricksonLopez.DomainPrimitives.Diagnostics.DomainPrimitivesDiagnostics).Assembly;

        // Act & Assert
        foreach (var satellite in SatelliteNamespaces)
        {
            AssertDoesNotDependOn(coreAssembly, satellite, $"Primitives Core must not depend on {satellite}");
        }
    }

    [Fact]
    public void Dapper_Should_Not_Depend_On_Other_Satellites()
    {
        var assembly = typeof(EricksonLopez.DomainPrimitives.Dapper.DomainPrimitiveTypeHandler<,>).Assembly;
        var forbidden = new[]
        {
            "EricksonLopez.DomainPrimitives.EFCore",
            "EricksonLopez.DomainPrimitives.AspNetCore",
            "EricksonLopez.DomainPrimitives.OpenApi"
        };

        foreach (var dep in forbidden)
        {
            AssertDoesNotDependOn(assembly, dep, $"Dapper must not depend on {dep}");
        }
    }

    [Fact]
    public void AspNetCore_Should_Not_Depend_On_Other_Satellites()
    {
        var assembly = typeof(EricksonLopez.DomainPrimitives.AspNetCore.DomainPrimitiveModelBinder<>).Assembly;
        var forbidden = new[]
        {
            "EricksonLopez.DomainPrimitives.EFCore",
            "EricksonLopez.DomainPrimitives.Dapper",
            "EricksonLopez.DomainPrimitives.OpenApi"
        };

        foreach (var dep in forbidden)
        {
            AssertDoesNotDependOn(assembly, dep, $"AspNetCore must not depend on {dep}");
        }
    }

    [Fact]
    public void Testing_SDK_Should_Not_Depend_On_Infrastructure_Satellites()
    {
        var assembly = typeof(EricksonLopez.DomainPrimitives.Testing.DomainPrimitiveFakeFactory).Assembly;

        foreach (var satellite in SatelliteNamespaces)
        {
            AssertDoesNotDependOn(assembly, satellite, $"Testing SDK must not depend on {satellite}");
        }
    }

    internal static void AssertDoesNotDependOn(Assembly assembly, string forbiddenNamespaceOrAssembly, string because)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        ArgumentException.ThrowIfNullOrWhiteSpace(forbiddenNamespaceOrAssembly);

        const BindingFlags DeclaredMembers =
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

        var referencedViolations = assembly
            .GetReferencedAssemblies()
            .Select(static a => a.Name)
            .Where(name => MatchesNamespaceOrPrefix(name, forbiddenNamespaceOrAssembly))
            .ToList();

        referencedViolations.Should().BeEmpty(because);

        var violations = new List<string>();

        foreach (var type in GetLoadableTypes(assembly))
        {
            var visited = new HashSet<Type>();

            InspectType(type, type, forbiddenNamespaceOrAssembly, visited, violations);
            InspectType(type.BaseType, type, forbiddenNamespaceOrAssembly, visited, violations);

            foreach (var iface in type.GetInterfaces())
            {
                InspectType(iface, type, forbiddenNamespaceOrAssembly, visited, violations);
            }

            if (type.IsGenericType)
            {
                foreach (var genericArg in type.GetGenericArguments())
                {
                    InspectGenericParameterOrArgument(genericArg, type, forbiddenNamespaceOrAssembly, visited, violations);
                }
            }

            InspectCustomAttributes(CustomAttributeData.GetCustomAttributes(type), type, forbiddenNamespaceOrAssembly, visited, violations);

            foreach (var field in type.GetFields(DeclaredMembers))
            {
                InspectType(field.FieldType, type, forbiddenNamespaceOrAssembly, visited, violations);
                InspectCustomAttributes(CustomAttributeData.GetCustomAttributes(field), type, forbiddenNamespaceOrAssembly, visited, violations);
            }

            foreach (var property in type.GetProperties(DeclaredMembers))
            {
                InspectType(property.PropertyType, type, forbiddenNamespaceOrAssembly, visited, violations);
                InspectCustomAttributes(CustomAttributeData.GetCustomAttributes(property), type, forbiddenNamespaceOrAssembly, visited, violations);
            }

            foreach (var evt in type.GetEvents(DeclaredMembers))
            {
                InspectType(evt.EventHandlerType, type, forbiddenNamespaceOrAssembly, visited, violations);
                InspectCustomAttributes(CustomAttributeData.GetCustomAttributes(evt), type, forbiddenNamespaceOrAssembly, visited, violations);
            }

            foreach (var ctor in type.GetConstructors(DeclaredMembers))
            {
                InspectMethodBase(ctor, type, forbiddenNamespaceOrAssembly, visited, violations);
            }

            foreach (var method in type.GetMethods(DeclaredMembers))
            {
                InspectType(method.ReturnType, type, forbiddenNamespaceOrAssembly, visited, violations);
                InspectCustomAttributes(CustomAttributeData.GetCustomAttributes(method.ReturnParameter), type, forbiddenNamespaceOrAssembly, visited, violations);
                if (method.IsGenericMethod)
                {
                    foreach (var genericArg in method.GetGenericArguments())
                    {
                        InspectGenericParameterOrArgument(genericArg, type, forbiddenNamespaceOrAssembly, visited, violations);
                    }
                }
                InspectMethodBase(method, type, forbiddenNamespaceOrAssembly, visited, violations);
            }
        }

        violations.Should().BeEmpty(because);
    }

    private static IEnumerable<Type> GetLoadableTypes(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            return ex.Types.Where(static t => t is not null)!;
        }
    }

    private static void InspectMethodBase(
        MethodBase methodBase,
        Type ownerType,
        string forbiddenPrefix,
        HashSet<Type> visited,
        List<string> violations)
    {
        InspectCustomAttributes(CustomAttributeData.GetCustomAttributes(methodBase), ownerType, forbiddenPrefix, visited, violations);

        foreach (var parameter in methodBase.GetParameters())
        {
            InspectType(parameter.ParameterType, ownerType, forbiddenPrefix, visited, violations);
            InspectCustomAttributes(CustomAttributeData.GetCustomAttributes(parameter), ownerType, forbiddenPrefix, visited, violations);
        }

        MethodBody? body;
        try
        {
            body = methodBase.GetMethodBody();
        }
        catch
        {
            body = null;
        }

        if (body is not null)
        {
            foreach (var local in body.LocalVariables)
            {
                InspectType(local.LocalType, ownerType, forbiddenPrefix, visited, violations);
            }
        }
    }

    private static void InspectCustomAttributes(
        IList<CustomAttributeData> attributes,
        Type ownerType,
        string forbiddenPrefix,
        HashSet<Type> visited,
        List<string> violations)
    {
        foreach (var attr in attributes)
        {
            InspectType(attr.AttributeType, ownerType, forbiddenPrefix, visited, violations);
            foreach (var ctorArg in attr.ConstructorArguments)
            {
                InspectCustomAttributeTypedArgument(ctorArg, ownerType, forbiddenPrefix, visited, violations);
            }

            foreach (var namedArg in attr.NamedArguments)
            {
                InspectCustomAttributeTypedArgument(namedArg.TypedValue, ownerType, forbiddenPrefix, visited, violations);
            }
        }
    }

    private static void InspectCustomAttributeTypedArgument(
        CustomAttributeTypedArgument arg,
        Type ownerType,
        string forbiddenPrefix,
        HashSet<Type> visited,
        List<string> violations)
    {
        InspectType(arg.ArgumentType, ownerType, forbiddenPrefix, visited, violations);
        if (arg.Value is Type typeValue)
        {
            InspectType(typeValue, ownerType, forbiddenPrefix, visited, violations);
        }
        else if (arg.Value is IReadOnlyCollection<CustomAttributeTypedArgument> nestedArgs)
        {
            foreach (var nested in nestedArgs)
            {
                InspectCustomAttributeTypedArgument(nested, ownerType, forbiddenPrefix, visited, violations);
            }
        }
    }

    private static void InspectGenericParameterOrArgument(
        Type genericArg,
        Type ownerType,
        string forbiddenPrefix,
        HashSet<Type> visited,
        List<string> violations)
    {
        if (genericArg.IsGenericParameter)
        {
            foreach (var constraint in genericArg.GetGenericParameterConstraints())
            {
                InspectType(constraint, ownerType, forbiddenPrefix, visited, violations);
            }
        }
        else
        {
            InspectType(genericArg, ownerType, forbiddenPrefix, visited, violations);
        }
    }

    private static void InspectType(
        Type? candidate,
        Type ownerType,
        string forbiddenPrefix,
        HashSet<Type> visited,
        List<string> violations)
    {
        if (candidate is null)
        {
            return;
        }

        while (candidate.HasElementType)
        {
            candidate = candidate.GetElementType();
            if (candidate is null)
            {
                return;
            }
        }

        if (candidate.IsGenericParameter)
        {
            foreach (var constraint in candidate.GetGenericParameterConstraints())
            {
                InspectType(constraint, ownerType, forbiddenPrefix, visited, violations);
            }
            return;
        }

        if (!visited.Add(candidate))
        {
            return;
        }

        if (MatchesNamespaceOrPrefix(candidate.Namespace, forbiddenPrefix) ||
            MatchesNamespaceOrPrefix(candidate.Assembly.GetName().Name, forbiddenPrefix))
        {
            violations.Add($"{ownerType.FullName} -> {candidate.FullName}");
        }

        if (candidate.IsGenericType)
        {
            foreach (var arg in candidate.GetGenericArguments())
            {
                InspectGenericParameterOrArgument(arg, ownerType, forbiddenPrefix, visited, violations);
            }
        }
    }

    private static bool MatchesNamespaceOrPrefix(string? value, string forbiddenPrefix)
    {
        if (string.IsNullOrEmpty(value))
        {
            return false;
        }

        return string.Equals(value, forbiddenPrefix, StringComparison.Ordinal) ||
               value.StartsWith(forbiddenPrefix + ".", StringComparison.Ordinal);
    }
}




