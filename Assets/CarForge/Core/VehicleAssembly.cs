using System.Collections.Generic;

namespace CarForge.Core
{
    /// <summary>Visible build progress. Each production step advances a vehicle to the next value.</summary>
    public enum AssemblyState { Rails, Chassis, Body, Powertrain, Wheels, Finished }

    /// <summary>A module placed in vehicle space (origin on the ground below the wheelbase centre).</summary>
    public struct PlacedPart
    {
        public ModuleDef Module;
        public float X, Y, Z;
        public float Yaw, Tilt;
        public float ScaleX, ScaleY, ScaleZ;
        public int PartId;
    }

    /// <summary>Resolves sockets into placements. Pure data in, pure data out.</summary>
    public static class VehicleAssembly
    {
        public const float NominalHub = 0.34f; // hub height all modules are authored against

        public static List<PlacedPart> Build(Catalog catalog, VehicleDefinition v, AssemblyState state)
        {
            var parts = new List<PlacedPart>();
            ModuleDef M(Slot s) => catalog.Get(v.modules[(int)s]);
            var chassis = M(Slot.Chassis);
            if (chassis == null) return parts;

            var front = Find(chassis, "axle.front");
            var rear = Find(chassis, "axle.rear");
            var wheels = M(Slot.Wheels);
            float centre = (front.z + rear.z) * 0.5f;
            float lift = wheels.radius - NominalHub; // wheel size changes ride height

            void Add(ModuleDef m, Slot slot, Socket s, float px, float py, float pz, bool mirror = false)
            {
                float sx = m.fit ? s.w : 1, sy = m.fit && s.h > 0 ? s.h : 1;
                parts.Add(new PlacedPart
                {
                    Module = m, PartId = 1 + (int)slot,
                    X = px + (mirror ? -s.x : s.x), Y = py + s.y + lift, Z = pz + s.z - centre,
                    Yaw = (s.back ? 180 : 0) + (mirror ? 180 : 0), Tilt = s.tilt,
                    ScaleX = sx, ScaleY = sy, ScaleZ = slot == Slot.Cabin ? chassis.bay : 1
                });
            }

            Add(chassis, Slot.Chassis, new Socket(), 0, 0, 0);
            if (state >= AssemblyState.Body)
            {
                var f = M(Slot.Front); var c = M(Slot.Cabin); var r = M(Slot.Rear);
                var cowl = Mount(chassis, f); var tail = Mount(chassis, r);
                Add(f, Slot.Front, cowl, 0, 0, 0);
                Add(c, Slot.Cabin, Mount(chassis, c), 0, 0, 0);
                Add(r, Slot.Rear, tail, 0, 0, 0);
                if (state >= AssemblyState.Powertrain)
                    Add(M(Slot.Engine), Slot.Engine, Find(f, "engine.bay"), 0, 0, cowl.z);
                if (state >= AssemblyState.Finished)
                {
                    Add(M(Slot.Grille), Slot.Grille, Mount(f, M(Slot.Grille)), 0, 0, cowl.z);
                    var lampSocket = Mount(f, M(Slot.Lamps));
                    Add(M(Slot.Lamps), Slot.Lamps, lampSocket, 0, 0, cowl.z);
                    // Lamps face forward on both sides, so mirror the position but not the yaw.
                    Add(M(Slot.Lamps), Slot.Lamps, new Socket { x = -lampSocket.x, y = lampSocket.y, z = lampSocket.z }, 0, 0, cowl.z);
                    Add(M(Slot.Bumper), Slot.Bumper, Find(f, "bumper.front"), 0, 0, cowl.z);
                    Add(M(Slot.Bumper), Slot.Bumper, Find(r, "bumper.rear"), 0, 0, tail.z);
                }
            }
            if (state >= AssemblyState.Wheels)
                foreach (var axle in new[] { front, rear })
                {
                    Add(wheels, Slot.Wheels, axle, 0, 0, 0);
                    Add(wheels, Slot.Wheels, axle, 0, 0, 0, true);
                }
            return parts;
        }

        static Socket Find(ModuleDef m, string name)
        {
            foreach (var s in m.sockets) if (s.name == name) return s;
            throw new System.FormatException($"Module '{m.id}' has no socket '{name}'");
        }

        static Socket Mount(ModuleDef host, ModuleDef guest)
        {
            foreach (var n in guest.mount.Split('|'))
                foreach (var s in host.sockets) if (s.name == n) return s;
            throw new System.FormatException($"'{guest.id}' cannot be mounted on '{host.id}'");
        }
    }
}
