// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.AspNetCore;
using EricksonLopez.DomainPrimitives.AspNetCore.Routing;
using EricksonLopez.DomainPrimitives.UnitTests.TestTypes;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

namespace FakeExternal
{
    public interface IDomainPrimitive
    {
        bool IsDefault { get; }
    }

    [AttributeUsage(AttributeTargets.Struct)]
    public sealed class ValueObjectAttribute : Attribute;
}

[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1050:Declare types in namespaces")]
public interface IGlobalPlainInterface
{
    bool IsDefault { get; }
}

namespace EricksonLopez.DomainPrimitives
{
    [AttributeUsage(AttributeTargets.Struct)]
    internal sealed class DummyNonVoAttribute : Attribute;

    public interface INonDomainInterface
    {
        bool IsDefault { get; }
    }
}

namespace EricksonLopez.DomainPrimitives.AspNetCore.UnitTests
{

    public sealed class AspNetCoreIntegrationSurfaceTests
    {
        [AttributeUsage(AttributeTargets.Struct)]
        private sealed class AspNetCoreAttribute : Attribute;

        [AttributeUsage(AttributeTargets.Struct)]
        private sealed class EFCoreAttribute : Attribute;

        [AttributeUsage(AttributeTargets.Struct)]
        private sealed class DapperAttribute : Attribute;

        [AttributeUsage(AttributeTargets.Struct)]
        private sealed class OpenApiAttribute : Attribute;

        [AttributeUsage(AttributeTargets.Struct)]
        private sealed class DomainPrimitivesDefaultsAttribute : Attribute;

        [AspNetCore]
        private readonly record struct PlainWithAspNetCoreAttr(int X);

        [EFCore]
        private readonly record struct PlainWithEFCoreAttr(int X);

        [Dapper]
        private readonly record struct PlainWithDapperAttr(int X);

        [OpenApi]
        private readonly record struct PlainWithOpenApiAttr(int X);

        [DomainPrimitivesDefaults]
        private readonly record struct PlainWithDefaultsAttr(int X);

        private readonly struct PlainWithIsDefault(bool isDefault)
        {
            public bool IsDefault { get; } = isDefault;
        }

        private readonly struct PlainWithFakeInterface : FakeExternal.IDomainPrimitive, IComparable<int>
        {
            public bool IsDefault => true;
            public int CompareTo(int other) => 0;
        }

        [FakeExternal.ValueObject]
        private readonly struct PlainWithFakeValueObjectAttr(bool isDefault)
        {
            public bool IsDefault { get; } = isDefault;
        }

        [ValueObject]
        private readonly record struct NestedOuterVo(EmailAddress InnerEmail)
        {
            public bool IsDefault => InnerEmail.IsDefault;
        }

        [EricksonLopez.DomainPrimitives.DummyNonVo]
        private readonly struct PlainWithDummyDpAttr(bool isDefault)
        {
            public bool IsDefault { get; } = isDefault;
        }

        private readonly struct PlainWithDpNamespaceNonPrimitiveInterface : EricksonLopez.DomainPrimitives.INonDomainInterface
        {
            public bool IsDefault => true;
        }

        private readonly struct PlainWithGlobalInterface : IGlobalPlainInterface
        {
            public bool IsDefault => true;
        }

        private readonly record struct AttrFreeInterfacePrimitive(string Value)
            : IDomainPrimitive<AttrFreeInterfacePrimitive, string>, IComparable<AttrFreeInterfacePrimitive>
        {
            public static string PrimitiveName => "AttrFreeInterfacePrimitive";
            public bool IsDefault => string.IsNullOrEmpty(Value);
            public static AttrFreeInterfacePrimitive Create(string value) => new(value);
            public static bool TryCreate(string value, out AttrFreeInterfacePrimitive result, out Validation.PrimitiveError validationError)
            {
                result = new(value);
                validationError = default;
                return true;
            }
            public int CompareTo(AttrFreeInterfacePrimitive other) => string.Compare(Value, other.Value, StringComparison.Ordinal);
        }

        [ValueObject]
        private readonly record struct AttrOnlyValueObject(string Code)
        {
            public bool IsDefault => string.IsNullOrEmpty(Code);
        }

        private sealed class SampleRequestDto
        {
            private EmailAddress _writeOnly;
            public EmailAddress RequiredEmail { get; set; }
            public EmailAddress? OptionalEmail { get; set; }
            public AttrOnlyValueObject RequiredVo { get; set; }
            public int PlainInt { get; set; }
            public EmailAddress WriteOnlyEmail { set => _writeOnly = value; }
            public EmailAddress this[int index] => _writeOnly;
        }

        private sealed class TestModelBinderProviderContext : ModelBinderProviderContext
        {
            private static readonly EmptyModelMetadataProvider Provider = new();

            public TestModelBinderProviderContext(Type modelType)
            {
                Metadata = Provider.GetMetadataForType(modelType);
                MetadataProvider = Provider;
                BindingInfo = new BindingInfo();
            }

            public override BindingInfo BindingInfo { get; }
            public override ModelMetadata Metadata { get; }
            public override IModelMetadataProvider MetadataProvider { get; }
            public override IModelBinder CreateBinder(ModelMetadata metadata) => throw new NotSupportedException();
        }

        private sealed class TestEndpointFilterInvocationContext : EndpointFilterInvocationContext
        {
            public TestEndpointFilterInvocationContext(params object?[] args)
            {
                HttpContext = new DefaultHttpContext();
                Arguments = args;
            }

            public override HttpContext HttpContext { get; }
            public override IList<object?> Arguments { get; }
            public override T GetArgument<T>(int index) => (T)Arguments[index]!;
        }

        [Fact]
        public void DefaultDomainPrimitiveActionFilter_Order_ReturnsMinus2100()
        {
            var filter = new DefaultDomainPrimitiveActionFilter();
            filter.Order.Should().Be(-2100);
        }

        [Fact]
        public void DefaultDomainPrimitiveActionFilter_OnActionExecuting_ValidatesDirectAndDtoPrimitives()
        {
            var filter = new DefaultDomainPrimitiveActionFilter();

            Action nullAct = () => filter.OnActionExecuting(null!);
            nullAct.Should().Throw<ArgumentNullException>();

            var actionContext = new ActionContext(new DefaultHttpContext(), new RouteData(), new ActionDescriptor());
            var args = new Dictionary<string, object?>
            {
                ["nullArg"] = null,
                ["strArg"] = "hello",
                ["intArg"] = 42,
                ["ctArg"] = CancellationToken.None,
                ["sysArg"] = DateTime.UtcNow,
                ["sysGenericArg"] = new KeyValuePair<string, EmailAddress>("k", default),
                ["aspNetGenericArg"] = new ActionResult<EmailAddress>(default(EmailAddress)),
                ["httpArg"] = new DefaultHttpContext(),
                ["plainIsDefaultArg"] = new PlainWithIsDefault(true),
                ["fakeInterfaceArg"] = new PlainWithFakeInterface(),
                ["fakeAttrArg"] = new PlainWithFakeValueObjectAttr(true),
                ["dummyDpAttrArg"] = new PlainWithDummyDpAttr(true),
                ["dpNsIfaceArg"] = new PlainWithDpNamespaceNonPrimitiveInterface(),
                ["globalIfaceArg"] = new PlainWithGlobalInterface(),
                ["validEmail"] = EmailAddress.Create("valid@example.com"),
                ["defaultEmail"] = default(EmailAddress),
                ["outerVo"] = new NestedOuterVo(default),
                ["dto"] = new SampleRequestDto
                {
                    RequiredEmail = default,
                    OptionalEmail = null,
                    RequiredVo = default,
                    PlainInt = 7,
                    WriteOnlyEmail = EmailAddress.Create("write@example.com"),
                },
            };
            var execContext = new ActionExecutingContext(actionContext, new List<IFilterMetadata>(), args, new object());

            filter.OnActionExecuting(execContext);

            execContext.ModelState.IsValid.Should().BeFalse();
            execContext.ModelState.ContainsKey("defaultEmail").Should().BeTrue();
            execContext.ModelState["defaultEmail"]!.Errors.Should().ContainSingle(e =>
                e.ErrorMessage == "The defaultEmail value is required and must be a valid EmailAddress.");
            execContext.ModelState.ContainsKey("outerVo").Should().BeTrue();
            execContext.ModelState.ContainsKey("InnerEmail").Should().BeFalse();
            execContext.ModelState.ContainsKey("RequiredEmail").Should().BeTrue();
            execContext.ModelState["RequiredEmail"]!.Errors.Should().ContainSingle(e =>
                e.ErrorMessage == "The RequiredEmail field is required and must be a valid EmailAddress.");
            execContext.ModelState.ContainsKey("RequiredVo").Should().BeTrue();
            execContext.ModelState.ContainsKey("validEmail").Should().BeFalse();
            execContext.ModelState.ContainsKey("OptionalEmail").Should().BeFalse();
            execContext.ModelState.ContainsKey("sysGenericArg").Should().BeFalse();
            execContext.ModelState.ContainsKey("Value").Should().BeFalse();
            execContext.ModelState.ContainsKey("plainIsDefaultArg").Should().BeFalse();
            execContext.ModelState.ContainsKey("fakeInterfaceArg").Should().BeFalse();
            execContext.ModelState.ContainsKey("fakeAttrArg").Should().BeFalse();
            execContext.ModelState.ContainsKey("dummyDpAttrArg").Should().BeFalse();
            execContext.ModelState.ContainsKey("dpNsIfaceArg").Should().BeFalse();
            execContext.ModelState.ContainsKey("globalIfaceArg").Should().BeFalse();

            var executedContext = new ActionExecutedContext(actionContext, new List<IFilterMetadata>(), new object());
            filter.OnActionExecuted(executedContext);
        }

        [Fact]
        public void DefaultDomainPrimitiveActionFilter_OnActionExecuting_ValidDtoPasses()
        {
            var filter = new DefaultDomainPrimitiveActionFilter();
            var actionContext = new ActionContext(new DefaultHttpContext(), new RouteData(), new ActionDescriptor());
            var args = new Dictionary<string, object?>
            {
                ["dto"] = new SampleRequestDto
                {
                    RequiredEmail = EmailAddress.Create("ok@example.com"),
                    OptionalEmail = default(EmailAddress),
                    RequiredVo = new AttrOnlyValueObject("V1"),
                    PlainInt = 1,
                },
            };
            var execContext = new ActionExecutingContext(actionContext, new List<IFilterMetadata>(), args, new object());

            filter.OnActionExecuting(execContext);

            execContext.ModelState.IsValid.Should().BeTrue();
        }

        [Fact]
        public async Task DefaultDomainPrimitiveActionFilter_InvokeAsync_ValidAndInvalidPayloadsBehaveAsExpected()
        {
            var filter = new DefaultDomainPrimitiveActionFilter();

            Func<Task> nullCtxAct = async () => await filter.InvokeAsync(null!, _ => ValueTask.FromResult<object?>("ok"));
            await nullCtxAct.Should().ThrowAsync<ArgumentNullException>();

            Func<Task> nullNextAct = async () => await filter.InvokeAsync(new TestEndpointFilterInvocationContext(), null!);
            await nullNextAct.Should().ThrowAsync<ArgumentNullException>();

            var validCtx = new TestEndpointFilterInvocationContext(null, EmailAddress.Create("ok@example.com"));
            bool nextCalled = false;
            var okResult = await filter.InvokeAsync(validCtx, _ =>
            {
                nextCalled = true;
                return ValueTask.FromResult<object?>("passed");
            });
            nextCalled.Should().BeTrue();
            okResult.Should().Be("passed");

            var invalidCtx = new TestEndpointFilterInvocationContext(default(EmailAddress), default(AttrOnlyValueObject));
            bool invalidNextCalled = false;
            var invalidResult = await filter.InvokeAsync(invalidCtx, _ =>
            {
                invalidNextCalled = true;
                return ValueTask.FromResult<object?>("should-not-run");
            });
            invalidNextCalled.Should().BeFalse();
            invalidResult.Should().BeOfType<Microsoft.AspNetCore.Http.HttpResults.ProblemHttpResult>();
            var problemResult = (Microsoft.AspNetCore.Http.HttpResults.ProblemHttpResult)invalidResult!;
            problemResult.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
            var valProblem = problemResult.ProblemDetails.Should().BeOfType<HttpValidationProblemDetails>().Subject;
            valProblem.Errors.Should().ContainKey("arg0");
            valProblem.Errors.Should().ContainKey("arg1");
        }

        [Fact]
        public void DomainPrimitiveFallbackModelBinderProvider_GetBinder_ResolvesPrimitivesAndRejectsOthers()
        {
            var provider = new DomainPrimitiveFallbackModelBinderProvider();

            Action nullAct = () => provider.GetBinder(null!);
            nullAct.Should().Throw<ArgumentNullException>();

            provider.GetBinder(new TestModelBinderProviderContext(typeof(string))).Should().BeNull();
            provider.GetBinder(new TestModelBinderProviderContext(typeof(int))).Should().BeNull();
            provider.GetBinder(new TestModelBinderProviderContext(typeof(PlainWithAspNetCoreAttr))).Should().BeNull();
            provider.GetBinder(new TestModelBinderProviderContext(typeof(PlainWithEFCoreAttr))).Should().BeNull();
            provider.GetBinder(new TestModelBinderProviderContext(typeof(PlainWithDapperAttr))).Should().BeNull();
            provider.GetBinder(new TestModelBinderProviderContext(typeof(PlainWithOpenApiAttr))).Should().BeNull();
            provider.GetBinder(new TestModelBinderProviderContext(typeof(PlainWithDefaultsAttr))).Should().BeNull();
            provider.GetBinder(new TestModelBinderProviderContext(typeof(PlainWithFakeInterface))).Should().BeNull();
            provider.GetBinder(new TestModelBinderProviderContext(typeof(PlainWithDpNamespaceNonPrimitiveInterface))).Should().BeNull();
            provider.GetBinder(new TestModelBinderProviderContext(typeof(PlainWithGlobalInterface))).Should().BeNull();

            provider.GetBinder(new TestModelBinderProviderContext(typeof(AttrFreeInterfacePrimitive)))
                .Should().BeOfType<DomainPrimitiveModelBinder<AttrFreeInterfacePrimitive>>();

            provider.GetBinder(new TestModelBinderProviderContext(typeof(EmailAddress)))
                .Should().BeOfType<DomainPrimitiveModelBinder<EmailAddress>>();
            provider.GetBinder(new TestModelBinderProviderContext(typeof(EmailAddress?)))
                .Should().BeOfType<DomainPrimitiveModelBinder<EmailAddress>>();
            provider.GetBinder(new TestModelBinderProviderContext(typeof(AttrOnlyValueObject)))
                .Should().BeOfType<DomainPrimitiveModelBinder<AttrOnlyValueObject>>();
        }

        [Fact]
        public void DomainPrimitivesMvcBuilderExtensions_Registrations_AreIdempotentAndValidateNulls()
        {
            Action nullOptsAct = () => ((MvcOptions)null!).AddDomainPrimitivesModelBinding();
            nullOptsAct.Should().Throw<ArgumentNullException>();

            Action nullRemoveAct = () => ((MvcOptions)null!).RemoveGuidRouteConstraints();
            nullRemoveAct.Should().Throw<ArgumentNullException>();

            Action nullServicesAct = () => ((IServiceCollection)null!).AddDomainPrimitivesModelBinding();
            nullServicesAct.Should().Throw<ArgumentNullException>();

            Action nullBuilderAct = () => ((IMvcBuilder)null!).AddDomainPrimitivesModelBinding();
            nullBuilderAct.Should().Throw<ArgumentNullException>();

            var options = new MvcOptions();
            options.AddDomainPrimitivesModelBinding().AddDomainPrimitivesModelBinding();

            options.ModelBinderProviders.Should().ContainSingle(p => p is DomainPrimitiveFallbackModelBinderProvider);
            options.ModelBinderProviders[0].Should().BeOfType<DomainPrimitiveFallbackModelBinderProvider>();
            options.Filters.Should().ContainSingle(f => f is DefaultDomainPrimitiveActionFilter);
            options.Conventions.Should().ContainSingle(c => c is RemoveGuidRouteConstraintConvention);

            var services = new ServiceCollection();
            services.AddDomainPrimitivesModelBinding();
            using var sp = services.BuildServiceProvider();
            var configured = sp.GetRequiredService<IOptions<MvcOptions>>().Value;
            configured.ModelBinderProviders.Should().ContainSingle(p => p is DomainPrimitiveFallbackModelBinderProvider);
            configured.Filters.Should().ContainSingle(f => f is DefaultDomainPrimitiveActionFilter);
            configured.Conventions.Should().ContainSingle(c => c is RemoveGuidRouteConstraintConvention);

            var mvcServices = new ServiceCollection();
            var mvcBuilder = mvcServices.AddControllers();
            mvcBuilder.AddDomainPrimitivesModelBinding().Should().BeSameAs(mvcBuilder);
            using var mvcSp = mvcServices.BuildServiceProvider();
            var mvcConfigured = mvcSp.GetRequiredService<IOptions<MvcOptions>>().Value;
            mvcConfigured.ModelBinderProviders.Should().Contain(p => p is DomainPrimitiveFallbackModelBinderProvider);
        }
    }
}
