// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.ApplicationModels;
using Microsoft.AspNetCore.Mvc.Routing;

namespace EricksonLopez.DomainPrimitives.AspNetCore.Routing;

/// <summary>
/// Provides an ASP.NET Core <see cref="IApplicationModelConvention"/> that strips <c>:guid</c> inline route constraints
/// from attribute route templates so syntactically invalid UUID route segments reach model binding and
/// deterministically return <c>400 Bad Request</c> ProblemDetails instead of falling through as <c>404 Not Found</c>.
/// </summary>
public sealed partial class RemoveGuidRouteConstraintConvention : IApplicationModelConvention
{
    /// <summary>
    /// Inspects controller action route templates in <paramref name="application"/> and removes <c>:guid</c> inline constraints
    /// when doing so will not create an ambiguous route collision with a sibling action.
    /// </summary>
    /// <param name="application">The MVC <see cref="ApplicationModel"/> to transform.</param>
    /// <exception cref="ArgumentNullException"><paramref name="application"/> is <see langword="null"/>.</exception>
    public void Apply(ApplicationModel application)
    {
        ArgumentNullException.ThrowIfNull(application);

        List<(SelectorModel Selector, string? ControllerTemplate, string EffectiveTemplate, HashSet<string> HttpMethods)> allCandidates =
            application.Controllers
                .SelectMany(CollectControllerRouteCandidates)
                .ToList();

        foreach (var candidate in allCandidates)
        {
            string rawTemplate = candidate.Selector.AttributeRouteModel!.Template!;
            if (!GuidConstraintRegex().IsMatch(rawTemplate))
            {
                continue;
            }

            string strippedTemplate = GuidConstraintRegex().Replace(rawTemplate, "$1");
            string strippedEffective = CombineTemplates(candidate.ControllerTemplate, strippedTemplate);

            if (WouldCollideWithSiblingParameterRoute(candidate, strippedEffective, allCandidates))
            {
                continue;
            }

            candidate.Selector.AttributeRouteModel!.Template = strippedTemplate;
        }
    }

    private static List<(SelectorModel Selector, string? ControllerTemplate, string EffectiveTemplate, HashSet<string> HttpMethods)> CollectControllerRouteCandidates(
        ControllerModel controller)
    {
        var list = new List<(SelectorModel Selector, string? ControllerTemplate, string EffectiveTemplate, HashSet<string> HttpMethods)>();
        string? defaultControllerTemplate = controller.Selectors
            .FirstOrDefault(static s => s.AttributeRouteModel?.Template is not null)
            ?.AttributeRouteModel?.Template;

        foreach (ActionModel action in controller.Actions)
        {
            foreach (SelectorModel selector in action.Selectors)
            {
                if (selector.AttributeRouteModel?.Template is not { Length: > 0 } actionTemplate)
                {
                    continue;
                }

                HashSet<string> verbs = ExtractHttpMethods(selector);
                string effective = CombineTemplates(defaultControllerTemplate, actionTemplate);
                list.Add((selector, defaultControllerTemplate, effective, verbs));
            }
        }

        return list;
    }

    private static bool WouldCollideWithSiblingParameterRoute(
        (SelectorModel Selector, string? ControllerTemplate, string EffectiveTemplate, HashSet<string> HttpMethods) current,
        string strippedEffective,
        List<(SelectorModel Selector, string? ControllerTemplate, string EffectiveTemplate, HashSet<string> HttpMethods)> siblings)
    {
        string[] strippedSegments = SplitRouteSegments(strippedEffective);

        foreach (var sibling in siblings)
        {
            if (ReferenceEquals(sibling.Selector, current.Selector))
            {
                continue;
            }

            if (!HttpVerbsOverlap(current.HttpMethods, sibling.HttpMethods))
            {
                continue;
            }

            string siblingComparison = sibling.Selector.AttributeRouteModel?.Template is { } sibTpl
                ? CombineTemplates(sibling.ControllerTemplate, GuidConstraintRegex().Replace(sibTpl, "$1"))
                : sibling.EffectiveTemplate;

            string[] siblingSegments = SplitRouteSegments(siblingComparison);
            if (strippedSegments.Length != siblingSegments.Length)
            {
                continue;
            }

            bool allSegmentsAmbiguous = true;
            for (int i = 0; i < strippedSegments.Length; i++)
            {
                bool leftParam = IsParameterSegment(strippedSegments[i]);
                bool rightParam = IsParameterSegment(siblingSegments[i]);

                if (leftParam && rightParam)
                {
                    continue;
                }

                if (!leftParam && !rightParam &&
                    string.Equals(strippedSegments[i], siblingSegments[i], StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                allSegmentsAmbiguous = false;
                break;
            }

            if (allSegmentsAmbiguous)
            {
                return true;
            }
        }

        return false;
    }

    private static HashSet<string> ExtractHttpMethods(SelectorModel selector)
    {
        var verbs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (object meta in selector.EndpointMetadata)
        {
            if (meta is IActionHttpMethodProvider provider)
            {
                foreach (string method in provider.HttpMethods)
                {
                    verbs.Add(method);
                }
            }
        }

        return verbs;
    }

    private static bool HttpVerbsOverlap(HashSet<string> left, HashSet<string> right)
    {
        if (left.Count == 0 || right.Count == 0)
        {
            return true;
        }

        foreach (string verb in left)
        {
            if (right.Contains(verb))
            {
                return true;
            }
        }

        return false;
    }

    private static string CombineTemplates(string? controllerTemplate, string actionTemplate)
    {
        if (actionTemplate.StartsWith('/') || actionTemplate.StartsWith("~/", StringComparison.Ordinal))
        {
            return actionTemplate.TrimStart('~', '/');
        }

        if (string.IsNullOrWhiteSpace(controllerTemplate))
        {
            return actionTemplate.Trim('/');
        }

        return $"{controllerTemplate.Trim('/')}/{actionTemplate.Trim('/')}";
    }

    private static string[] SplitRouteSegments(string template)
        => template.Split('/', StringSplitOptions.RemoveEmptyEntries);

    private static bool IsParameterSegment(string segment)
        => segment.Length >= 2 && segment[0] == '{' && segment[^1] == '}';

    [GeneratedRegex(@"(\{[^{}:]+):guid(?=[?:}])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex GuidConstraintRegex();
}
