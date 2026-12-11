using Unity.Entities;
using Unity.Mathematics;

namespace Nettle.XR.Entities {
    public struct NettleDisplayData : IComponentData {
        public bool IsActive;
        public ulong TrackingSequence;
        public double LastTrackedAgeSeconds;
        public NettleDevice Device;
        public NettleTrackingState Tracking;
        public NettleDisplayFormat Format;
        public float2 PhysicalSizeMeters;
        public float2 LocalSize;
        public int2 EyeResolution;
        public int2 PackedResolution;
        public float PackedRefreshHz;
        public float4x4 PanelToWorld;
        public float4x4 PanelMetersToWorld;
        public float3 LeftEyeInPanel;
        public float3 RightEyeInPanel;
        public bool HasHeadRotation;
        public quaternion HeadRotationInPanel;

        public float3 HeadInPanel => (LeftEyeInPanel + RightEyeInPanel) * .5f;
        public float3 HeadWorld => math.transform(PanelToWorld, HeadInPanel);
    }

    [WorldSystemFilter(WorldSystemFilterFlags.LocalSimulation)]
    [UpdateInGroup(typeof(SimulationSystemGroup), OrderFirst = true)]
    public partial class NettleDisplayDataSystem : SystemBase {
        private Entity _singleton;

        protected override void OnCreate() => _singleton = EntityManager.CreateEntity(typeof(NettleDisplayData));

        protected override void OnUpdate() {
            if (!NettleXR.TryGetFrame(out var frame)) {
                EntityManager.SetComponentData(_singleton, default(NettleDisplayData));
                return;
            }

            EntityManager.SetComponentData(_singleton, new NettleDisplayData {
                IsActive = true,
                TrackingSequence = frame.TrackingSequence,
                LastTrackedAgeSeconds = frame.LastTrackedAgeSeconds,
                Device = frame.Device,
                Tracking = frame.Tracking,
                Format = frame.Format,
                PhysicalSizeMeters = frame.PhysicalSizeMeters,
                LocalSize = frame.LocalSize,
                EyeResolution = new int2(frame.EyeResolution.x, frame.EyeResolution.y),
                PackedResolution = new int2(frame.PackedResolution.x, frame.PackedResolution.y),
                PackedRefreshHz = frame.PackedRefreshHz,
                PanelToWorld = frame.PanelToWorld,
                PanelMetersToWorld = frame.PanelMetersToWorld,
                LeftEyeInPanel = frame.LeftEyeInPanel,
                RightEyeInPanel = frame.RightEyeInPanel,
                HasHeadRotation = frame.HasHeadRotation,
                HeadRotationInPanel = frame.HeadRotationInPanel
            });
        }

        protected override void OnDestroy() {
            if (EntityManager.Exists(_singleton)) {
                EntityManager.DestroyEntity(_singleton);
            }
        }
    }
}
