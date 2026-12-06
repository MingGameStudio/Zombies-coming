Cannon Tower
============
Stylized sandstone cannon tower modeled from CannonTowerReference.jpg.

Blender source: Art/Blender/CannonTower.blend
Unity model: Assets/Models/CannonTower/CannonTower.fbx
Preview: Art/Blender/CannonTowerPreview.png

The source stays outside Assets to avoid Unity importing both .blend and .fbx.
The packed palette is also supplied as a PNG with a matching URP/Lit material.
The preview studio is not exported.

Hierarchy:
  CannonTower             ground-level origin, meter scale
    TowerBase             stationary tower, doorway and battlements
    CannonMount           centered yaw pivot, turntable and support
      Cannon              separate barrel, breech and copper band; pitch pivot
        Muzzle            projectile spawn point at the open muzzle

Unity:
  Drag CannonTower.fbx into a scene. The URP material is remapped automatically.
  Rotate CannonMount about its local Y axis to aim horizontally.
  Rotate Cannon about its local X axis to elevate the barrel.
  Muzzle.forward is the firing direction.
  Keep imported hierarchy optimization disabled to preserve these transforms.
  Model width is approximately 2.8 meters; height is approximately 4.43 meters.
  Scale the root uniformly to suit the game.
  No animations, colliders or gameplay scripts are included.
  Extreme downward elevation can intersect the decorative battlements.

Blender:
  Cannon is a distinct mesh and can be selected/rotated without the tower.
  Rotate CannonMount about Blender Z for yaw and Cannon about Blender X for pitch.
  The Preview Studio collection is hidden in the viewport, but renders normally.

Rebuild from repository root:
  /Applications/Blender.app/Contents/MacOS/Blender --background --python-exit-code 1 --python Art/Blender/generate_cannon_tower.py

The generator replaces only this model's source, preview, palette and FBX files.
The FBX export explicitly converts both meshes and nested pivots to Y-up.
Unity import was checked for independent yaw/pitch, meter scale, muzzle direction,
and automatic URP material remapping. The model contains 24,112 triangles.
