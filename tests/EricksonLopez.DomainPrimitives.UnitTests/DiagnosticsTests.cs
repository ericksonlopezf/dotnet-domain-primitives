// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.Threading.Tasks;
using AwesomeAssertions;
using EricksonLopez.DomainPrimitives.Diagnostics;
using Xunit;

namespace EricksonLopez.DomainPrimitives.UnitTests
{
    [Collection("Diagnostics")]
    public class DiagnosticsTests
    {
        [Fact]
        public void DomainPrimitivesDiagnostics_ListenerName_And_Meter_Constants_ShouldBeExpected()
        {
            DomainPrimitivesDiagnostics.ListenerName.Should().Be("EricksonLopez.DomainPrimitives");
            DomainPrimitivesDiagnostics.Source.Name.Should().Be("EricksonLopez.DomainPrimitives");
            DomainPrimitivesDiagnostics.Meter.Name.Should().Be("EricksonLopez.DomainPrimitives");
            DomainPrimitivesDiagnostics.Meter.Version.Should().Be("4.0.0");
            DomainPrimitivesMetrics.MeterName.Should().Be("EricksonLopez.DomainPrimitives");
        }

        [Fact]
        public void DomainPrimitivesDiagnostics_WriteValidationSuccess_WithListener_ShouldLog()
        {
            var observer = new DirectDiagnosticObserver();
            using var subscription = DomainPrimitivesDiagnostics.Source.Subscribe(observer);

            DomainPrimitivesDiagnostics.WriteValidationSuccess("TestPrimitive");

            observer.SuccessPayload.Should().NotBeNull();
            observer.SuccessPayload?.PrimitiveName.Should().Be("TestPrimitive");
        }

        [Fact]
        public void DomainPrimitivesDiagnostics_WriteValidationFailure_WithListener_ShouldLog()
        {
            var observer = new DirectDiagnosticObserver();
            using var subscription = DomainPrimitivesDiagnostics.Source.Subscribe(observer);

            DomainPrimitivesDiagnostics.WriteValidationFailure("TestPrimitive", "Error1", "Message");

            observer.FailurePayload.Should().NotBeNull();
            observer.FailurePayload?.PrimitiveName.Should().Be("TestPrimitive");
            observer.FailurePayload?.ErrorType.Should().Be("Error1");
            observer.FailurePayload?.ErrorMessage.Should().Be("Message");
        }

        [Fact]
        public void DomainPrimitivesDiagnostics_DirectWrites_WhenNoListeners_DoNotThrow()
        {
            var actSuccess = () => DomainPrimitivesDiagnostics.WriteValidationSuccess("DirectPrimitive");
            actSuccess.Should().NotThrow();

            var actFailure = () => DomainPrimitivesDiagnostics.WriteValidationFailure("DirectPrimitive", "ERR_CODE", "Error message");
            actFailure.Should().NotThrow();
        }

        [Fact]
        public void DomainPrimitivesDiagnostics_WriteValidationSuccess_WithExactEventPredicate_ShouldCheckExactName()
        {
            var observer = new DirectDiagnosticObserver();
            using var subscription = DomainPrimitivesDiagnostics.Source.Subscribe(observer, name => name == "ValidationSuccess");

            DomainPrimitivesDiagnostics.WriteValidationSuccess("ExactPrimitiveSuccess");

            observer.SuccessPayload.Should().NotBeNull();
            observer.SuccessPayload?.PrimitiveName.Should().Be("ExactPrimitiveSuccess");
        }

        [Fact]
        public void DomainPrimitivesDiagnostics_WriteValidationFailure_WithExactEventPredicate_ShouldCheckExactName()
        {
            var observer = new DirectDiagnosticObserver();
            using var subscription = DomainPrimitivesDiagnostics.Source.Subscribe(observer, name => name == "ValidationFailure");

            DomainPrimitivesDiagnostics.WriteValidationFailure("ExactPrimitiveFail", "FORMAT", "Exact fail msg");

            observer.FailurePayload.Should().NotBeNull();
            observer.FailurePayload?.PrimitiveName.Should().Be("ExactPrimitiveFail");
            observer.FailurePayload?.ErrorType.Should().Be("FORMAT");
            observer.FailurePayload?.ErrorMessage.Should().Be("Exact fail msg");
        }

        [Fact]
        public void ValidationPayloads_Properties_AreInitializedCorrectly()
        {
            var successPayload = new DomainPrimitivesDiagnostics.ValidationSuccessPayload("PrimitiveA");
            successPayload.PrimitiveName.Should().Be("PrimitiveA");

            var failurePayload = new DomainPrimitivesDiagnostics.ValidationFailurePayload("PrimitiveB", "CODE", "Description");
            failurePayload.PrimitiveName.Should().Be("PrimitiveB");
            failurePayload.ErrorType.Should().Be("CODE");
            failurePayload.ErrorMessage.Should().Be("Description");
        }

        [Fact]
        public void DomainPrimitivesMetrics_DefaultIsEnabled_ShouldBeTrue()
        {
            DomainPrimitivesMetrics.IsEnabled.Should().BeTrue();
        }

        [Fact]
        public void DomainPrimitivesMetrics_ConcurrentToggling_PreservesStateDeterministically()
        {
            var original = DomainPrimitivesMetrics.IsEnabled;
            try
            {
                Parallel.For(0, 1000, i =>
                {
                    DomainPrimitivesMetrics.IsEnabled = (i % 2 == 0);
                    _ = DomainPrimitivesMetrics.IsEnabled;
                });
            }
            finally
            {
                DomainPrimitivesMetrics.IsEnabled = original;
            }
        }

        [Fact]
        public void DomainPrimitivesMetrics_RecordCreation_ShouldRecordMetric_WhenEnabled()
        {
            long recordedValue = 0;
            var tags = new List<KeyValuePair<string, object?>>();
            string description = "";
            string meterName = "";
            string meterVersion = "";

            using var listener = CreateMeterListener("domain_primitive.creation", (val, tagList, desc, mName, mVersion) =>
            {
                recordedValue = val;
                tags.AddRange(tagList);
                description = desc;
                meterName = mName;
                meterVersion = mVersion;
            });

            DomainPrimitivesMetrics.RecordCreation("MyPrimitive");

            recordedValue.Should().Be(1);
            tags.Should().Contain(new KeyValuePair<string, object?>("primitive_type", "MyPrimitive"));
            description.Should().Be("Number of domain primitives successfully created by type.");
            meterName.Should().Be("EricksonLopez.DomainPrimitives");
            meterVersion.Should().Be("4.0.0");
        }

        [Fact]
        public void DomainPrimitivesMetrics_RecordCreation_ShouldNotRecordMetric_WhenDisabled()
        {
            WithDisabledMetrics(() =>
            {
                long recordedValue = 0;
                using var listener = CreateMeterListener("domain_primitive.creation", (val, _, _, _, _) =>
                {
                    recordedValue = val;
                });

                DomainPrimitivesMetrics.RecordCreation("MyPrimitive");

                recordedValue.Should().Be(0);
            });
        }

        [Fact]
        public void DomainPrimitivesMetrics_RecordValidationSuccess_ShouldRecordMetric()
        {
            long recordedValue = 0;
            var tags = new List<KeyValuePair<string, object?>>();
            string description = "";

            using var listener = CreateMeterListener("domain_primitive.validation.success", (val, tagList, desc, _, _) =>
            {
                recordedValue = val;
                tags.AddRange(tagList);
                description = desc;
            });

            DomainPrimitivesMetrics.RecordValidationSuccess("SuccessPrimitive");

            recordedValue.Should().Be(1);
            tags.Should().Contain(new KeyValuePair<string, object?>("primitive_type", "SuccessPrimitive"));
            description.Should().Be("Number of successfully validated domain primitives.");
        }

        [Fact]
        public void DomainPrimitivesMetrics_RecordValidationSuccess_ShouldNotRecordMetric_WhenDisabled()
        {
            WithDisabledMetrics(() =>
            {
                long recordedValue = 0;
                using var listener = CreateMeterListener("domain_primitive.validation.success", (val, _, _, _, _) =>
                {
                    recordedValue = val;
                });

                DomainPrimitivesMetrics.RecordValidationSuccess("SuccessPrimitive");

                recordedValue.Should().Be(0);
            });
        }

        [Fact]
        public void DomainPrimitivesMetrics_RecordValidationFailure_ShouldRecordMetric()
        {
            long recordedValue = 0;
            var tags = new List<KeyValuePair<string, object?>>();
            string description = "";

            using var listener = CreateMeterListener("domain_primitive.validation.failure", (val, tagList, desc, _, _) =>
            {
                recordedValue = val;
                tags.AddRange(tagList);
                description = desc;
            });

            DomainPrimitivesMetrics.RecordValidationFailure("FailPrimitive", "ErrType", "ErrMsg");

            recordedValue.Should().Be(1);
            tags.Should().Contain(new KeyValuePair<string, object?>("primitive_type", "FailPrimitive"));
            tags.Should().Contain(new KeyValuePair<string, object?>("error_type", "ErrType"));
            description.Should().Be("Number of domain primitives that failed validation.");
        }

        [Fact]
        public void DomainPrimitivesMetrics_RecordValidationFailure_ShouldNotRecordMetric_WhenDisabled()
        {
            WithDisabledMetrics(() =>
            {
                long recordedValue = 0;
                using var listener = CreateMeterListener("domain_primitive.validation.failure", (val, _, _, _, _) =>
                {
                    recordedValue = val;
                });

                DomainPrimitivesMetrics.RecordValidationFailure("FailPrimitive", "ErrType", "ErrMsg");

                recordedValue.Should().Be(0);
            });
        }

        [Fact]
        public void DomainPrimitivesMetrics_RecordValidationSuccess_ShouldAlsoWriteToDiagnosticListener()
        {
            var observer = new DirectDiagnosticObserver();
            using var subscription = DomainPrimitivesDiagnostics.Source.Subscribe(observer);

            DomainPrimitivesMetrics.RecordValidationSuccess("EmailAddress");

            observer.SuccessPayload.Should().NotBeNull();
            observer.SuccessPayload?.PrimitiveName.Should().Be("EmailAddress");
        }

        [Fact]
        public void DomainPrimitivesMetrics_RecordValidationFailure_ShouldAlsoWriteToDiagnosticListener()
        {
            var observer = new DirectDiagnosticObserver();
            using var subscription = DomainPrimitivesDiagnostics.Source.Subscribe(observer);

            DomainPrimitivesMetrics.RecordValidationFailure("EmailAddress", "FORMAT", "Invalid email format");

            observer.FailurePayload.Should().NotBeNull();
            observer.FailurePayload?.PrimitiveName.Should().Be("EmailAddress");
            observer.FailurePayload?.ErrorType.Should().Be("FORMAT");
            observer.FailurePayload?.ErrorMessage.Should().Be("Invalid email format");
        }

        [Fact]
        public void DomainPrimitiveEventSource_OnValidationFailed_InvokesSubscribers()
        {
            ValidationFailureEventArgs? capturedArgs = null;
            EventHandler<ValidationFailureEventArgs> handler = (sender, args) =>
            {
                capturedArgs = args;
            };

            DomainPrimitiveEventSource.OnValidationFailed += handler;
            try
            {
                DomainPrimitivesDiagnostics.WriteValidationFailure("EmailPrimitive", "INVALID_FORMAT", "Invalid format");
                capturedArgs.Should().NotBeNull();
                capturedArgs!.Value.PrimitiveName.Should().Be("EmailPrimitive");
                capturedArgs!.Value.ErrorType.Should().Be("INVALID_FORMAT");
                capturedArgs!.Value.ErrorMessage.Should().Be("Invalid format");
            }
            finally
            {
                DomainPrimitiveEventSource.OnValidationFailed -= handler;
            }
        }

        [Fact]
        public void DomainPrimitiveEventSource_EventSubscriptionAndInvocation_ShouldWork()
        {
            bool wasCalled = false;
            EventHandler<ValidationFailureEventArgs> handler = (sender, args) =>
            {
                wasCalled = true;
                args.PrimitiveName.Should().Be("TestPrimitive");
                args.ErrorType.Should().Be("Error1");
                args.ErrorMessage.Should().Be("Message");
            };

            DomainPrimitiveEventSource.OnValidationFailed += handler;

            try
            {
                DomainPrimitivesDiagnostics.WriteValidationFailure("TestPrimitive", "Error1", "Message");
                wasCalled.Should().BeTrue();
            }
            finally
            {
                DomainPrimitiveEventSource.OnValidationFailed -= handler;
            }
        }

        /// <summary>
        /// Creates, configures, and starts a <see cref="MeterListener"/> to capture measurements published by the Domain Primitives meter.
        /// This is the official .NET BCL mechanism for testing System.Diagnostics.Metrics without third-party APM or telemetry dependencies.
        /// </summary>
        /// <param name="targetInstrumentName">The exact name of the instrument to listen to.</param>
        /// <param name="onMeasurement">Callback invoked whenever a measurement with its tags is recorded.</param>
        /// <returns>An active <see cref="MeterListener"/> instance that must be disposed when the test finishes.</returns>
        private static MeterListener CreateMeterListener(
            string targetInstrumentName,
            Action<long, List<KeyValuePair<string, object?>>, string, string, string> onMeasurement)
        {
            var listener = new MeterListener();
            string description = "";
            string meterName = "";
            string meterVersion = "";

            listener.InstrumentPublished = (instrument, l) =>
            {
                if (instrument.Name == targetInstrumentName)
                {
                    description = instrument.Description ?? "";
                    meterName = instrument.Meter.Name;
                    meterVersion = instrument.Meter.Version ?? "";
                    l.EnableMeasurementEvents(instrument);
                }
            };

            listener.SetMeasurementEventCallback<long>((instrument, measurement, tagsCollection, state) =>
            {
                var tags = new List<KeyValuePair<string, object?>>();
                foreach (var tag in tagsCollection)
                {
                    tags.Add(new KeyValuePair<string, object?>(tag.Key, tag.Value));
                }
                onMeasurement(measurement, tags, description, meterName, meterVersion);
            });

            listener.Start();
            return listener;
        }

        /// <summary>
        /// Executes an action with metrics temporarily disabled (<see cref="DomainPrimitivesMetrics.IsEnabled"/> = false)
        /// and guarantees that the original metric state is restored in a finally block to prevent test pollution.
        /// </summary>
        private static void WithDisabledMetrics(Action action)
        {
            var original = DomainPrimitivesMetrics.IsEnabled;
            try
            {
                DomainPrimitivesMetrics.IsEnabled = false;
                action();
            }
            finally
            {
                DomainPrimitivesMetrics.IsEnabled = original;
            }
        }

        private readonly record struct TelemetryTestPrimitive : IDomainPrimitive<TelemetryTestPrimitive, string>
        {
            private TelemetryTestPrimitive(string value) => Value = value;
            public string Value { get; }
            public static string PrimitiveName => "TelemetryTestPrimitive";
            public bool IsDefault => string.IsNullOrEmpty(Value);
            public static TelemetryTestPrimitive Create(string value) => TryCreate(value, out var r, out var err) ? r : throw new DomainPrimitiveValidationException(err);
            public static bool TryCreate(string value, out TelemetryTestPrimitive result, out Validation.PrimitiveError validationError)
            {
                if (value == "bad")
                {
                    result = default;
                    validationError = new Validation.PrimitiveError("BAD_VAL", "Bad value.");
                    return false;
                }
                if (value == "null_err")
                {
                    result = default;
                    validationError = default;
                    return false;
                }
                result = new TelemetryTestPrimitive(value);
                validationError = Validation.PrimitiveError.None;
                return true;
            }
        }

        [Fact]
        public void DomainPrimitivesMetrics_TryCreateAndCreateWithTelemetry_RecordsSuccessAndFailureTelemetry()
        {
            long createdCount = 0;
            long successCount = 0;
            long failureCount = 0;
            using var l1 = CreateMeterListener("domain_primitive.creation", (v, _, _, _, _) => createdCount += v);
            using var l2 = CreateMeterListener("domain_primitive.validation.success", (v, _, _, _, _) => successCount += v);
            using var l3 = CreateMeterListener("domain_primitive.validation.failure", (v, _, _, _, _) => failureCount += v);
            var observer = new DirectDiagnosticObserver();
            using var sub = DomainPrimitivesDiagnostics.Source.Subscribe(observer);

            bool ok = DomainPrimitivesMetrics.TryCreateWithTelemetry<TelemetryTestPrimitive, string>("good", out var created, out var err);
            ok.Should().BeTrue();
            created.Value.Should().Be("good");
            err.IsError.Should().BeFalse();
            createdCount.Should().Be(1);
            successCount.Should().Be(1);
            observer.SuccessPayload?.PrimitiveName.Should().Be("TelemetryTestPrimitive");

            bool fail = DomainPrimitivesMetrics.TryCreateWithTelemetry<TelemetryTestPrimitive, string>("bad", out var badRes, out var failErr);
            fail.Should().BeFalse();
            badRes.Should().Be(default(TelemetryTestPrimitive));
            failErr.Code.Should().Be("BAD_VAL");
            failureCount.Should().Be(1);
            observer.FailurePayload?.ErrorType.Should().Be("BAD_VAL");
            observer.FailurePayload?.ErrorMessage.Should().Be("Bad value.");

            bool failNull = DomainPrimitivesMetrics.TryCreateWithTelemetry<TelemetryTestPrimitive, string>("null_err", out _, out _);
            failNull.Should().BeFalse();
            observer.FailurePayload?.ErrorType.Should().Be("VALIDATION_FAILED");
            observer.FailurePayload?.ErrorMessage.Should().Be("Validation failed.");

            var directCreated = DomainPrimitivesMetrics.CreateWithTelemetry<TelemetryTestPrimitive, string>("direct");
            directCreated.Value.Should().Be("direct");

            Action throwAct = () => DomainPrimitivesMetrics.CreateWithTelemetry<TelemetryTestPrimitive, string>("bad");
            throwAct.Should().Throw<DomainPrimitiveValidationException>()
                .Where(e => e.Error.Code == "BAD_VAL");
        }

        private sealed class DirectDiagnosticObserver : IObserver<KeyValuePair<string, object?>>
        {
            public DomainPrimitivesDiagnostics.ValidationSuccessPayload? SuccessPayload { get; private set; }
            public DomainPrimitivesDiagnostics.ValidationFailurePayload? FailurePayload { get; private set; }

            public void OnCompleted() { }
            public void OnError(Exception error) { }

            public void OnNext(KeyValuePair<string, object?> value)
            {
                if (value.Key == "ValidationSuccess" && value.Value is DomainPrimitivesDiagnostics.ValidationSuccessPayload success)
                {
                    SuccessPayload = success;
                }
                else if (value.Key == "ValidationFailure" && value.Value is DomainPrimitivesDiagnostics.ValidationFailurePayload failure)
                {
                    FailurePayload = failure;
                }
            }
        }
    }
}


