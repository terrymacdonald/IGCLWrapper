using System;
using System.Runtime.Versioning;
using Xunit;

namespace IGCLWrapper.FacadeTests
{
    [SupportedOSPlatform("windows")]
    [Collection("Passive")]
    [Trait("Category", "Passive")]
    public class IGCL3DHelperTests
    {
        [SkippableFact]
        public void GetSupported3DCapabilities_ShouldSucceedOrSkip()
        {
            var (api, adapter) = FacadeTestUtils.RequireAdapter();
            using (api)
            {
                var helper = api.Get3DHelper(adapter);
                var caps = FacadeTestUtils.InvokeOrSkip(() => helper.GetSupported3DCapabilities(), "3D capabilities unsupported");
                Skip.If(!caps.HasValue, "3D capabilities not supported on this hardware.");
                Assert.True(caps.Value.Size > 0);
            }
        }

        [Fact]
        public unsafe void ThreeDFeatureGetSetDto_ToNative_ShouldUseManagedFieldsAndNullPointers()
        {
            var dto = new ThreeDFeatureGetSetDto
            {
                FeatureType = ctl_3d_feature_t.CTL_3D_FEATURE_FRAME_LIMIT,
                ApplicationName = "FacadeTests",
                Set = true,
                ValueType = ctl_property_value_type_t.CTL_PROPERTY_VALUE_TYPE_BOOL,
                Value = new PropertyDto
                {
                    BoolType = new PropertyBooleanDto { Enable = true }
                },
                CustomValue = new System.Collections.Generic.List<byte> { 1, 2, 3, 4 }
            };

            var native = dto.ToNative();

            Assert.Equal((sbyte)Math.Min(dto.ApplicationName!.Length, sbyte.MaxValue), native.ApplicationNameLength);
            Assert.Equal(dto.CustomValue!.Count, native.CustomValueSize);
            Assert.True(native.ApplicationName == null);
            Assert.True(native.pCustomValue == null);
            Assert.Equal((byte)1, native.bSet);

            var fromNative = ThreeDFeatureGetSetDto.FromNative(native);
            Assert.Equal(dto.FeatureType, fromNative.FeatureType);
            Assert.Equal(dto.ValueType, fromNative.ValueType);
            Assert.Empty(fromNative.CustomValue);
        }

        [Fact]
        public void ThreeDFeatureEquality_UsesOnlyTheActiveValue()
        {
            var left = new ThreeDFeatureGetSetDto
            {
                ValueType = ctl_property_value_type_t.CTL_PROPERTY_VALUE_TYPE_CUSTOM,
                CustomValue = new System.Collections.Generic.List<byte> { 1, 2 }
            };
            var right = left;
            right.Value.BoolType.Enable = true;
            right.CustomValue = new System.Collections.Generic.List<byte> { 1, 2 };
            Assert.Equal(left, right);
            Assert.Equal(left.GetHashCode(), right.GetHashCode());
            right.CustomValue[1] = 3;
            Assert.NotEqual(left, right);

            left.ValueType = right.ValueType = ctl_property_value_type_t.CTL_PROPERTY_VALUE_TYPE_INT32;
            left.Value.IntType.Value = right.Value.IntType.Value = 42;
            Assert.Equal(left, right);
            Assert.Equal(left.GetHashCode(), right.GetHashCode());
            right.Value.IntType.Value++;
            Assert.NotEqual(left, right);
        }

        [Fact]
        public void ThreeDFeatureToNative_UsesValueTypeEvenWhenDisabled()
        {
            var dto = new ThreeDFeatureGetSetDto
            {
                ValueType = ctl_property_value_type_t.CTL_PROPERTY_VALUE_TYPE_ENUM,
                Value = new PropertyDto
                {
                    EnumType = new PropertyEnumDto { EnableType = 2 },
                    FloatType = new PropertyFloatDto { Enable = true, Value = 9 }
                }
            };
            Assert.Equal(2, (int)dto.ToNative().Value.EnumType.EnableType);

            dto.ValueType = ctl_property_value_type_t.CTL_PROPERTY_VALUE_TYPE_UINT32;
            dto.Value.UIntType = new PropertyUIntDto { Enable = false, Value = 37 };
            Assert.Equal((uint)37, dto.ToNative().Value.UIntType.Value);
        }

        [Fact]
        public void Create3DFeatureSetRequest_ShouldInitializeUsefulDefaults()
        {
            var value = new PropertyDto
            {
                UIntType = new PropertyUIntDto { Enable = true, Value = 120 }
            };

            var dto = IGCL3DHelper.Create3DFeatureSetRequest(
                ctl_3d_feature_t.CTL_3D_FEATURE_FRAME_LIMIT,
                ctl_property_value_type_t.CTL_PROPERTY_VALUE_TYPE_UINT32,
                value,
                "Game.exe");

            Assert.True(dto.Set);
            Assert.Equal(ctl_3d_feature_t.CTL_3D_FEATURE_FRAME_LIMIT, dto.FeatureType);
            Assert.Equal(ctl_property_value_type_t.CTL_PROPERTY_VALUE_TYPE_UINT32, dto.ValueType);
            Assert.Equal("Game.exe", dto.ApplicationName);
            Assert.True(dto.Value.UIntType.Enable);
            Assert.Equal((uint)120, dto.Value.UIntType.Value);
        }

        [Fact]
        public void ValidateSet3DFeatureRequest_DefaultDto_ShouldThrow()
        {
            var ex = Assert.Throws<ArgumentException>(() => IGCL3DHelper.ValidateSet3DFeatureRequest(default));
            Assert.Contains("default", ex.Message, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public void ThreeDFeatureCapsDto_ShouldRoundTripMetadata()
        {
            var native = new ctl_3d_feature_caps_t
            {
                Size = 32u,
                Version = 1,
                NumSupportedFeatures = 5u
            };

            var dto = ThreeDFeatureCapsDto.FromNative(native);
            Assert.Equal(native.Size, dto.Size);
            Assert.Equal(native.Version, dto.Version);
            Assert.Equal(native.NumSupportedFeatures, dto.NumSupportedFeatures);

            var roundtrip = dto.ToNative();
            Assert.Equal(native.NumSupportedFeatures, roundtrip.NumSupportedFeatures);
        }
    }
}
