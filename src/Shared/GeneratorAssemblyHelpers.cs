// Copyright © Erickson Lopez. MIT License.
using System;
using Microsoft.CodeAnalysis;

namespace EricksonLopez.DomainPrimitives.Internal;

internal static class GeneratorAssemblyHelpers
{
    public static bool ReferencesDomainPrimitives(IAssemblySymbol assembly)
    {
        if (assembly.Name is "EricksonLopez.DomainPrimitives" or "EricksonLopez.DomainPrimitives.Abstractions")
            return true;

        foreach (var module in assembly.Modules)
        {
            foreach (var referenced in module.ReferencedAssemblies)
            {
                if (referenced.Name is "EricksonLopez.DomainPrimitives.Abstractions" or "EricksonLopez.DomainPrimitives")
                    return true;
            }
        }

        return false;
    }
}
