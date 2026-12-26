// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using AwesomeAssertions;
using EricksonLopez.DomainPrimitives.UnitTests.TestTypes;
using Xunit;

namespace EricksonLopez.DomainPrimitives.ArchitectureTests;

/// <summary>
/// Architecture governance tests enforcing ValueObject deep immutability,
/// zero-reflection in JsonConverters, and struct readonly rules.
/// </summary>
public class ValueObjectArchitectureTests
{
    private static readonly Assembly UnitTestsAssembly = typeof(Address).Assembly;

    [Fact]
    public void ValueObjects_Must_Be_Readonly_Structs()
    {
        // BCL System.Reflection rule: ValueObject types must be value types
        var valueObjectTypes = UnitTestsAssembly.GetTypes()
            .Where(t => t.GetCustomAttributes().Any(a => a.GetType().Name == "ValueObjectAttribute"))
            .ToList();

        valueObjectTypes.Should().NotBeEmpty("At least one [ValueObject] type must exist in test types.");

        foreach (var voType in valueObjectTypes)
        {
            voType.IsValueType.Should().BeTrue($"ValueObject '{voType.Name}' must be a struct (value type).");

            bool isReadOnly = voType.GetCustomAttributes()
                .Any(a => a.GetType().Name == "IsReadOnlyAttribute" ||
                          a.GetType().FullName == "System.Runtime.CompilerServices.IsReadOnlyAttribute");

            isReadOnly.Should().BeTrue($"ValueObject '{voType.Name}' must be declared as a 'readonly record struct'.");
        }
    }

    [Fact]
    public void ValueObjects_Must_Have_Deep_Immutability_InitOnly_And_No_Mutable_Collections()
    {
        var valueObjectTypes = UnitTestsAssembly.GetTypes()
            .Where(t => t.GetCustomAttributes().Any(a => a.GetType().Name == "ValueObjectAttribute"))
            .ToList();

        var forbiddenCollectionTypes = new[]
        {
            typeof(Array),
            typeof(ArrayList),
            typeof(IList),
            typeof(IDictionary),
            typeof(List<>),
            typeof(Dictionary<,>),
            typeof(HashSet<>)
        };

        foreach (var voType in valueObjectTypes)
        {
            var properties = voType.GetProperties(BindingFlags.Public | BindingFlags.Instance);
            foreach (var prop in properties)
            {
                // Invariant 1: No public or non-init setters
                var setMethod = prop.GetSetMethod(nonPublic: true);
                if (setMethod is not null)
                {
                    bool isInitOnly = setMethod.ReturnParameter
                        .GetRequiredCustomModifiers()
                        .Contains(typeof(IsExternalInit));

                    isInitOnly.Should().BeTrue(
                        $"Property '{prop.Name}' on ValueObject '{voType.Name}' must be get-only or init-only, but found mutable setter.");
                }

                // Invariant 2: No mutable collection types
                var propType = prop.PropertyType;
                foreach (var forbidden in forbiddenCollectionTypes)
                {
                    if (forbidden.IsGenericTypeDefinition)
                    {
                        bool isGenericForbidden = propType.IsGenericType &&
                                                  propType.GetGenericTypeDefinition() == forbidden;
                        isGenericForbidden.Should().BeFalse(
                            $"Property '{prop.Name}' on ValueObject '{voType.Name}' has mutable collection type '{propType.Name}'.");
                    }
                    else
                    {
                        bool isForbidden = forbidden.IsAssignableFrom(propType) || propType.IsArray;
                        isForbidden.Should().BeFalse(
                            $"Property '{prop.Name}' on ValueObject '{voType.Name}' has mutable collection type '{propType.Name}'.");
                    }
                }
            }
        }
    }

    [Fact]
    public void Zero_Reflection_In_JsonConverters()
    {
        // Finds all JsonConverter types generated for ValueObjects
        var converterTypes = UnitTestsAssembly.GetTypes()
            .Where(t => t.IsClass && t.BaseType is not null &&
                        t.BaseType.IsGenericType &&
                        t.BaseType.GetGenericTypeDefinition() == typeof(JsonConverter<>))
            .ToList();

        converterTypes.Should().NotBeEmpty("At least one generated JsonConverter<T> must exist.");

        var forbiddenMethodNames = new HashSet<string>(StringComparer.Ordinal)
        {
            "Invoke",
            "GetValue",
            "SetValue",
            "CreateInstance",
            "GetMethod",
            "GetProperty",
            "GetField",
            "GetCustomAttribute"
        };

        foreach (var converterType in converterTypes)
        {
            var methods = converterType.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly);
            foreach (var method in methods)
            {
                var body = method.GetMethodBody();
                if (body is null) continue;

                var ilBytes = body.GetILAsByteArray() ?? Array.Empty<byte>();

                // Inspect method module metadata tokens for forbidden reflection API calls
                var module = method.Module;
                for (int i = 0; i < ilBytes.Length; i++)
                {
                    byte op = ilBytes[i];
                    // OpCodes.Call (0x28) or OpCodes.Callvirt (0x6F)
                    if (op == 0x28 || op == 0x6F)
                    {
                        if (i + 4 < ilBytes.Length)
                        {
                            int metadataToken = BitConverter.ToInt32(ilBytes, i + 1);
                            try
                            {
                                var member = module.ResolveMember(metadataToken);
                                if (member is MethodBase calledMethod)
                                {
                                    var declaringType = calledMethod.DeclaringType;
                                    if (declaringType is not null)
                                    {
                                        // Assert no calls to System.Reflection
                                        bool isReflection = declaringType.Namespace == "System.Reflection" ||
                                                            declaringType == typeof(Activator);

                                        if (isReflection && forbiddenMethodNames.Contains(calledMethod.Name))
                                        {
                                            Assert.Fail($"Forbidden reflection call '{declaringType.Name}.{calledMethod.Name}' found in {converterType.Name}.{method.Name}");
                                        }

                                        // Assert no calls to JsonSerializer.Deserialize with Type argument
                                        if (declaringType.FullName == "System.Text.Json.JsonSerializer" &&
                                            calledMethod.Name == "Deserialize" &&
                                            calledMethod.GetParameters().Any(p => p.ParameterType == typeof(Type)))
                                        {
                                            Assert.Fail($"Forbidden reflection-based JsonSerializer.Deserialize(..., Type) call found in {converterType.Name}.{method.Name}");
                                        }
                                    }
                                }
                            }
                            catch
                            {
                                // Token could not be resolved in module (ignore non-member metadata tokens)
                            }
                            i += 4;
                        }
                    }
                }
            }
        }
    }

    [Fact]
    public void Primitives_Must_Not_Have_Public_Parameterized_Constructors()
    {
        // Asserts that all domain primitives enforce invariant construction through factory methods
        var primitiveTypes = UnitTestsAssembly.GetTypes()
            .Where(t => t.IsValueType && t.GetInterfaces().Any(i =>
                i.IsGenericType &&
                (i.GetGenericTypeDefinition().Name == "IDomainPrimitive`1" ||
                 i.GetGenericTypeDefinition().Name == "IDomainPrimitive`2")))
            .ToList();

        primitiveTypes.Should().NotBeEmpty("Primitives must be present in unit test assembly.");

        foreach (var primType in primitiveTypes)
        {
            // Exclude C# compiler-synthesized record struct copy constructor (T(T original))
            var publicCtors = primType.GetConstructors(BindingFlags.Public | BindingFlags.Instance)
                .Where(c => !(c.GetParameters().Length == 1 && c.GetParameters()[0].ParameterType == primType))
                .Where(c => c.GetParameters().Length > 0)
                .ToList();

            publicCtors.Should().BeEmpty(
                $"Primitive '{primType.Name}' must NOT expose public parameterized constructors; creation must be via Create() or TryCreate().");
        }
    }

    [Fact]
    public void ArchitectureRules_NetArchTest_Satellites_ShouldNotDependOnInternalImplementations()
    {
        // Enforce with BCL System.Reflection that core domain abstractions have zero dependencies on satellites or internal generators
        var abstractionsAssembly = typeof(IDomainPrimitive<>).Assembly;

        DependencyRulesTests.AssertDoesNotDependOn(
            abstractionsAssembly,
            "EricksonLopez.DomainPrimitives.Generators",
            "Abstractions assembly must not depend on Generators");
    }
}
