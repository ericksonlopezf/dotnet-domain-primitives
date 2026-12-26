// Copyright © Erickson Lopez. MIT License.
using System;
using System.Reflection;
using EricksonLopez.DomainPrimitives.AspNetCore;
using EricksonLopez.DomainPrimitives.AspNetCore.Routing;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApplicationModels;
using Xunit;

namespace EricksonLopez.DomainPrimitives.AspNetCore.UnitTests;

public sealed class RemoveGuidRouteConstraintConventionTests
{
    private sealed class DummyController;

    [Fact]
    public void Apply_StripsGuidConstraint_WhilePreservingStaticSiblingRoutes()
    {
        var app = new ApplicationModel();
        var controller = new ControllerModel(typeof(DummyController).GetTypeInfo(), []);
        controller.Selectors.Add(new SelectorModel
        {
            AttributeRouteModel = new AttributeRouteModel(new RouteAttribute("api/v1/branches"))
        });

        var getById = new ActionModel(typeof(object).GetMethod(nameof(ToString))!, []);
        var getByIdSelector = new SelectorModel
        {
            AttributeRouteModel = new AttributeRouteModel(new HttpGetAttribute("{id:guid}"))
        };
        getByIdSelector.EndpointMetadata.Add(new HttpGetAttribute("{id:guid}"));
        getById.Selectors.Add(getByIdSelector);

        var summary = new ActionModel(typeof(object).GetMethod(nameof(GetHashCode))!, []);
        var summarySelector = new SelectorModel
        {
            AttributeRouteModel = new AttributeRouteModel(new HttpGetAttribute("summary"))
        };
        summarySelector.EndpointMetadata.Add(new HttpGetAttribute("summary"));
        summary.Selectors.Add(summarySelector);

        controller.Actions.Add(getById);
        controller.Actions.Add(summary);
        app.Controllers.Add(controller);

        var convention = new RemoveGuidRouteConstraintConvention();
        convention.Apply(app);

        Assert.Equal("{id}", getByIdSelector.AttributeRouteModel!.Template);
        Assert.Equal("summary", summarySelector.AttributeRouteModel!.Template);
    }

    [Fact]
    public void Apply_PreservesGuidConstraint_WhenSiblingParameterRouteWouldCollideOnSameVerb()
    {
        var app = new ApplicationModel();
        var controller = new ControllerModel(typeof(DummyController).GetTypeInfo(), []);

        var byGuid = new ActionModel(typeof(object).GetMethod(nameof(ToString))!, []);
        var byGuidSelector = new SelectorModel
        {
            AttributeRouteModel = new AttributeRouteModel(new HttpGetAttribute("items/{id:guid}"))
        };
        byGuidSelector.EndpointMetadata.Add(new HttpGetAttribute("items/{id:guid}"));
        byGuid.Selectors.Add(byGuidSelector);

        var bySlug = new ActionModel(typeof(object).GetMethod(nameof(GetHashCode))!, []);
        var bySlugSelector = new SelectorModel
        {
            AttributeRouteModel = new AttributeRouteModel(new HttpGetAttribute("items/{slug:alpha}"))
        };
        bySlugSelector.EndpointMetadata.Add(new HttpGetAttribute("items/{slug:alpha}"));
        bySlug.Selectors.Add(bySlugSelector);

        controller.Actions.Add(byGuid);
        controller.Actions.Add(bySlug);
        app.Controllers.Add(controller);

        new RemoveGuidRouteConstraintConvention().Apply(app);

        Assert.Equal("items/{id:guid}", byGuidSelector.AttributeRouteModel!.Template);
    }

    [Fact]
    public void RemoveGuidRouteConstraintConvention_RemoveGuidRouteConstraints_RegistersConventionIdempotently()
    {
        var options = new MvcOptions();
        options.RemoveGuidRouteConstraints().RemoveGuidRouteConstraints();

        Assert.Single(options.Conventions);
    }

    [Fact]
    public void Apply_NullApplication_ThrowsArgumentNullException()
    {
        var convention = new RemoveGuidRouteConstraintConvention();
        Assert.Throws<ArgumentNullException>(() => convention.Apply(null!));
    }

    [Fact]
    public void Apply_DifferentVerbsAndDifferentSegments_StripsGuidConstraint()
    {
        var app = new ApplicationModel();
        var controller = new ControllerModel(typeof(DummyController).GetTypeInfo(), []);
        controller.Selectors.Add(new SelectorModel
        {
            AttributeRouteModel = new AttributeRouteModel(new RouteAttribute("/api/v1/"))
        });

        // Rooted slash & tilde templates bypass controller template prefix
        var getById = new ActionModel(typeof(object).GetMethod(nameof(ToString))!, []);
        var getSelector = new SelectorModel
        {
            AttributeRouteModel = new AttributeRouteModel(new HttpGetAttribute("/direct/{id:guid}"))
        };
        getSelector.EndpointMetadata.Add(new HttpGetAttribute("/direct/{id:guid}"));
        getById.Selectors.Add(getSelector);

        var postBySlug = new ActionModel(typeof(object).GetMethod(nameof(GetHashCode))!, []);
        var postSelector = new SelectorModel
        {
            AttributeRouteModel = new AttributeRouteModel(new HttpPostAttribute("~/direct/{slug:alpha}"))
        };
        postSelector.EndpointMetadata.Add(new HttpPostAttribute("~/direct/{slug:alpha}"));
        postBySlug.Selectors.Add(postSelector);

        // Extra segment length mismatch does not collide on same GET verb
        var longer = new ActionModel(typeof(object).GetMethod(nameof(GetType))!, []);
        var longerSelector = new SelectorModel
        {
            AttributeRouteModel = new AttributeRouteModel(new HttpGetAttribute("~/direct/{id:guid}/details"))
        };
        longerSelector.EndpointMetadata.Add(new HttpGetAttribute("~/direct/{id:guid}/details"));
        longer.Selectors.Add(longerSelector);

        // Single-char literal segments and malformed parameter-like tokens guard IsParameterSegment
        var singleChar = new ActionModel(typeof(object).GetMethod(nameof(Equals), new[] { typeof(object) })!, []);
        var singleCharSelector = new SelectorModel
        {
            AttributeRouteModel = new AttributeRouteModel(new HttpGetAttribute("~/direct/a/{x:guid}"))
        };
        singleCharSelector.EndpointMetadata.Add(new HttpGetAttribute("~/direct/a/{x:guid}"));
        singleChar.Selectors.Add(singleCharSelector);

        var braceLiteral = new ActionModel(typeof(object).GetMethod(nameof(ReferenceEquals))!, []);
        var openBracePart = "{a";
        var closeBracePart = "b}";
        var braceSelector = new SelectorModel
        {
            AttributeRouteModel = new AttributeRouteModel(new HttpGetAttribute("placeholder"))
        };
        braceSelector.AttributeRouteModel.Template = $"~/direct/{openBracePart}/{closeBracePart}";
        braceSelector.EndpointMetadata.Add(new HttpGetAttribute("placeholder"));
        braceLiteral.Selectors.Add(braceSelector);

        // Selector with null template is ignored safely
        var noRoute = new ActionModel(typeof(object).GetMethod(nameof(ToString))!, []);
        noRoute.Selectors.Add(new SelectorModel { AttributeRouteModel = null });

        controller.Actions.Add(getById);
        controller.Actions.Add(postBySlug);
        controller.Actions.Add(longer);
        controller.Actions.Add(singleChar);
        controller.Actions.Add(braceLiteral);
        controller.Actions.Add(noRoute);
        app.Controllers.Add(controller);

        new RemoveGuidRouteConstraintConvention().Apply(app);

        Assert.Equal("/direct/{id}", getSelector.AttributeRouteModel!.Template);
        Assert.Equal("~/direct/{id}/details", longerSelector.AttributeRouteModel!.Template);
        Assert.Equal("~/direct/a/{x}", singleCharSelector.AttributeRouteModel!.Template);
    }

    [Fact]
    public void Apply_UnspecifiedVerbSiblingWithTildeRoute_PreservesGuidConstraintOnCollision()
    {
        var app = new ApplicationModel();
        var controller = new ControllerModel(typeof(DummyController).GetTypeInfo(), []);

        var getById = new ActionModel(typeof(object).GetMethod(nameof(ToString))!, []);
        var getSelector = new SelectorModel
        {
            AttributeRouteModel = new AttributeRouteModel(new HttpGetAttribute("~/items/{x}"))
        };
        getSelector.AttributeRouteModel.Template = "~/items/{id:guid}";
        getSelector.EndpointMetadata.Add(new HttpGetAttribute("~/items/{id:guid}"));
        getById.Selectors.Add(getSelector);

        // Sibling with empty HTTP methods (matches any verb) collides with "~/items/{id}"
        var anyVerbBySlug = new ActionModel(typeof(object).GetMethod(nameof(GetHashCode))!, []);
        var anySelector = new SelectorModel
        {
            AttributeRouteModel = new AttributeRouteModel(new RouteAttribute("/items/{slug}"))
        };
        anyVerbBySlug.Selectors.Add(anySelector);

        controller.Actions.Add(getById);
        controller.Actions.Add(anyVerbBySlug);
        app.Controllers.Add(controller);

        new RemoveGuidRouteConstraintConvention().Apply(app);

        Assert.Equal("~/items/{id:guid}", getSelector.AttributeRouteModel!.Template);
    }

    [Fact]
    public void Apply_DifferentStaticOrMalformedParamSegmentsAndTwoGuidSiblings_BehavesAsExpected()
    {
        var app = new ApplicationModel();
        var controller = new ControllerModel(typeof(DummyController).GetTypeInfo(), []);
        controller.Selectors.Add(new SelectorModel
        {
            AttributeRouteModel = new AttributeRouteModel(new RouteAttribute("   "))
        });

        // 1. Two GET sibling routes both with :guid collide cleanly -> preserve both
        var g1 = new ActionModel(typeof(object).GetMethod(nameof(ToString))!, []);
        var g1Sel = new SelectorModel { AttributeRouteModel = new AttributeRouteModel(new HttpGetAttribute("dual/{a:guid}")) };
        g1Sel.EndpointMetadata.Add(new HttpGetAttribute("dual/{a:guid}"));
        g1.Selectors.Add(g1Sel);

        var g2 = new ActionModel(typeof(object).GetMethod(nameof(GetHashCode))!, []);
        var g2Sel = new SelectorModel { AttributeRouteModel = new AttributeRouteModel(new HttpGetAttribute("dual/{b:guid}")) };
        g2Sel.EndpointMetadata.Add(new HttpGetAttribute("dual/{b:guid}"));
        g2.Selectors.Add(g2Sel);

        // 2. Different final static segments do NOT collide -> strip :guid
        var edit = new ActionModel(typeof(object).GetMethod(nameof(GetType))!, []);
        var editSel = new SelectorModel { AttributeRouteModel = new AttributeRouteModel(new HttpGetAttribute("v1/{id:guid}/edit")) };
        editSel.EndpointMetadata.Add(new HttpGetAttribute("v1/{id:guid}/edit"));
        edit.Selectors.Add(editSel);

        var del = new ActionModel(typeof(object).GetMethod(nameof(ToString))!, []);
        var delSel = new SelectorModel { AttributeRouteModel = new AttributeRouteModel(new HttpGetAttribute("v1/{id}/delete")) };
        delSel.EndpointMetadata.Add(new HttpGetAttribute("v1/{id}/delete"));
        del.Selectors.Add(delSel);

        // 3. Parameter vs static segment mismatch does NOT collide -> strip :guid
        var paramStatic = new ActionModel(typeof(object).GetMethod(nameof(GetHashCode))!, []);
        var psSel = new SelectorModel { AttributeRouteModel = new AttributeRouteModel(new HttpGetAttribute("p/{id:guid}/items")) };
        psSel.EndpointMetadata.Add(new HttpGetAttribute("p/{id:guid}/items"));
        paramStatic.Selectors.Add(psSel);

        var staticLiteral = new ActionModel(typeof(object).GetMethod(nameof(GetType))!, []);
        var slSel = new SelectorModel { AttributeRouteModel = new AttributeRouteModel(new HttpGetAttribute("p/static/items")) };
        slSel.EndpointMetadata.Add(new HttpGetAttribute("p/static/items"));
        staticLiteral.Selectors.Add(slSel);

        // 4. Segment ending with '}' (not starting with '{') is NOT a parameter; and "~/" bypasses whitespace/controller prefix
        var closeBrace = new ActionModel(typeof(object).GetMethod(nameof(ToString))!, []);
        var cbSel = new SelectorModel { AttributeRouteModel = new AttributeRouteModel(new HttpGetAttribute("placeholder")) };
        cbSel.AttributeRouteModel.Template = string.Concat("~", "/tilde/a", new string('}', 1), "/tail");
        cbSel.EndpointMetadata.Add(new HttpGetAttribute("placeholder"));
        closeBrace.Selectors.Add(cbSel);

        var tildeGuid = new ActionModel(typeof(object).GetMethod(nameof(GetHashCode))!, []);
        var tgSel = new SelectorModel { AttributeRouteModel = new AttributeRouteModel(new HttpGetAttribute("~/tilde/{id:guid}/tail")) };
        tgSel.EndpointMetadata.Add(new HttpGetAttribute("~/tilde/{id:guid}/tail"));
        tildeGuid.Selectors.Add(tgSel);

        // 5. Length-2 parameter "{}" vs sibling "{x}" collides when combined under whitespace controller template
        var len2Guid = new ActionModel(typeof(object).GetMethod(nameof(GetType))!, []);
        var l2Sel = new SelectorModel { AttributeRouteModel = new AttributeRouteModel(new HttpGetAttribute("placeholder")) };
        l2Sel.AttributeRouteModel.Template = "len/{x:guid}";
        l2Sel.EndpointMetadata.Add(new HttpGetAttribute("placeholder"));
        len2Guid.Selectors.Add(l2Sel);

        var len2Brace = new ActionModel(typeof(object).GetMethod(nameof(ToString))!, []);
        var lbSel = new SelectorModel { AttributeRouteModel = new AttributeRouteModel(new HttpGetAttribute("placeholder")) };
        lbSel.AttributeRouteModel.Template = string.Concat("len/", new string('{', 1), new string('}', 1));
        lbSel.EndpointMetadata.Add(new HttpGetAttribute("placeholder"));
        len2Brace.Selectors.Add(lbSel);

        controller.Actions.Add(g1);
        controller.Actions.Add(g2);
        controller.Actions.Add(edit);
        controller.Actions.Add(del);
        controller.Actions.Add(paramStatic);
        controller.Actions.Add(staticLiteral);
        controller.Actions.Add(closeBrace);
        controller.Actions.Add(tildeGuid);
        controller.Actions.Add(len2Guid);
        controller.Actions.Add(len2Brace);
        app.Controllers.Add(controller);

        new RemoveGuidRouteConstraintConvention().Apply(app);

        Assert.Equal("dual/{a:guid}", g1Sel.AttributeRouteModel!.Template);
        Assert.Equal("dual/{b:guid}", g2Sel.AttributeRouteModel!.Template);
        Assert.Equal("v1/{id}/edit", editSel.AttributeRouteModel!.Template);
        Assert.Equal("p/{id}/items", psSel.AttributeRouteModel!.Template);
        Assert.Equal("~/tilde/{id}/tail", tgSel.AttributeRouteModel!.Template);
        Assert.Equal("len/{x:guid}", l2Sel.AttributeRouteModel!.Template);
    }

    [Fact]
    public void Apply_DifferentControllerPrefixesWithSameActionTemplate_StripsGuidConstraint()
    {
        var app = new ApplicationModel();

        var c1 = new ControllerModel(typeof(DummyController).GetTypeInfo(), []);
        c1.Selectors.Add(new SelectorModel { AttributeRouteModel = new AttributeRouteModel(new RouteAttribute("api/v1")) });
        var a1 = new ActionModel(typeof(object).GetMethod(nameof(ToString))!, []);
        var a1Sel = new SelectorModel { AttributeRouteModel = new AttributeRouteModel(new HttpGetAttribute("items/{id:guid}")) };
        a1Sel.EndpointMetadata.Add(new HttpGetAttribute("items/{id:guid}"));
        a1.Selectors.Add(a1Sel);
        c1.Actions.Add(a1);

        var c2 = new ControllerModel(typeof(DummyController).GetTypeInfo(), []);
        c2.Selectors.Add(new SelectorModel { AttributeRouteModel = new AttributeRouteModel(new RouteAttribute("api/v2")) });
        var a2 = new ActionModel(typeof(object).GetMethod(nameof(GetHashCode))!, []);
        var a2Sel = new SelectorModel { AttributeRouteModel = new AttributeRouteModel(new HttpGetAttribute("items/{slug}")) };
        a2Sel.EndpointMetadata.Add(new HttpGetAttribute("items/{slug}"));
        a2.Selectors.Add(a2Sel);
        c2.Actions.Add(a2);

        app.Controllers.Add(c1);
        app.Controllers.Add(c2);

        new RemoveGuidRouteConstraintConvention().Apply(app);

        Assert.Equal("items/{id}", a1Sel.AttributeRouteModel!.Template);
    }
}
