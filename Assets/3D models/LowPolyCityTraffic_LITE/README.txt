LOW POLY CITY TRAFFIC PACK
9 game-ready stylized vehicles

CONTENTS
  sedan/      hatchback/   suv/
  sports/     pickup/      van/
  taxi/       police/      ambulance/

  Each folder contains the same vehicle in four formats:
     .glb    — drag & drop into Godot, three.js, Babylon, Blender
     .fbx    — Unity, Unreal Engine, Maya, 3ds Max
     .obj    — universal, any DCC (+ .mtl)
     .blend  — editable source (Blender 4.x / 5.x)
  plus 4 preview renders.

  pack_all.blend   — all nine vehicles in one scene
  cover_lineup.png — pack cover

TECHNICAL
  Triangles       ~8,000-10,600 per vehicle (LOD0), 79,000 for the whole pack
  Textures        none — flat colour materials only, no UV unwrap needed
  Details         separated door panel lines, door handles, headlight bezels
                  with inset lenses, and a different headlight style per body
                  type (twin round, slim strip, tall rectangular)
  Markings        taxi checkers, TAXI / POLICE / AMBULANCE lettering and the
                  ambulance stripe are real geometry — sharp at any distance,
                  no texture atlas needed
  Scale           real world, 1 unit = 1 metre
  Pivot           on the ground plane, centred between the wheels
  Facing          -Z (matches Unity / Unreal / Godot forward)
  Wheels          4 separate objects, pivot exactly at the hub centre,
                  all four spin around their local X axis in the same direction

HIERARCHY
  Vehicle (empty / root)
   +- Body        one mesh, 8 materials
   +- Wheel_FL    front left
   +- Wheel_FR    front right
   +- Wheel_RL    rear left
   +- Wheel_RR    rear right

QUICK START — UNITY
  Drag the .fbx into the project. Set Scale Factor 1, Convert Units on.
  Materials import as colour-only; switch them to URP/HDRP Lit if needed.

QUICK START — UNREAL
  Import the .fbx, uncheck "Combine Meshes" to keep the wheels separate.

QUICK START — GODOT
  Copy the .glb into the project folder, drag it into the scene. Done.

  Spinning the wheels (GDScript):
     const WHEEL_R := 0.36
     func _process(delta):
         var spin = speed * delta / WHEEL_R
         for w in [$Wheel_FL, $Wheel_FR, $Wheel_RL, $Wheel_RR]:
             w.rotate_object_local(Vector3.RIGHT, spin)

  For steering, wrap the front wheels in an empty node and rotate that node
  around Y, so steering and rolling do not fight each other.

RECOLOURING
  Every vehicle uses a single "Body" material. Change its base colour in the
  engine (material override) to get unlimited colour variants at no extra cost.

SUPPORT
  Questions, bug reports, requests for extra body types — write to the store page.
