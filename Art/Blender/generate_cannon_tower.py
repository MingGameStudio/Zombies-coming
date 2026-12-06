"""Run with Blender --background --python-exit-code 1 --python this_file.py."""

import json
import math
from pathlib import Path
import random

import bpy
from mathutils import Matrix, Vector


ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / "Art" / "Blender"
EXPORT = ROOT / "Assets" / "Models" / "CannonTower"
PALETTE = [
    (0.68, 0.55, 0.36, 0.22),
    (0.73, 0.60, 0.41, 0.22),
    (0.77, 0.65, 0.46, 0.22),
    (0.71, 0.58, 0.39, 0.22),
    (0.48, 0.38, 0.25, 0.18),
    (0.55, 0.24, 0.105, 0.28),
    (0.24, 0.245, 0.25, 0.42),
    (0.34, 0.35, 0.355, 0.44),
    (0.075, 0.069, 0.061, 0.10),
    (0.69, 0.32, 0.13, 0.30),
]
RNG = random.Random(34)


def activate(obj):
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj


def color_mesh(obj, color):
    obj.data.materials.clear()
    obj.data.materials.append(material)
    uv = obj.data.uv_layers.get("UVMap") or obj.data.uv_layers.new(name="UVMap")
    for loop in uv.data:
        loop.uv = ((color + 0.5) / len(PALETTE), 0.5)
    return obj


def finish(obj, color, bevel=0.035, smooth=True):
    activate(obj)
    if bevel:
        mod = obj.modifiers.new("Soft carved edges", "BEVEL")
        mod.width = bevel
        mod.segments = 3
        bpy.ops.object.modifier_apply(modifier=mod.name)
    for polygon in obj.data.polygons:
        polygon.use_smooth = smooth
    mod = obj.modifiers.new("Weighted corner normals", "WEIGHTED_NORMAL")
    mod.keep_sharp = True
    mod.weight = 50
    bpy.ops.object.modifier_apply(modifier=mod.name)
    return color_mesh(obj, color)


def cube(name, center, size, color, bevel=0.035):
    bpy.ops.mesh.primitive_cube_add(size=1, location=center)
    obj = bpy.context.object
    obj.name = name
    obj.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    return finish(obj, color, bevel)


def mesh(name, vertices, faces):
    data = bpy.data.meshes.new(name)
    data.from_pydata(vertices, [], faces)
    data.update()
    obj = bpy.data.objects.new(name, data)
    bpy.context.collection.objects.link(obj)
    return obj


def prism(name, outline, front, back):
    n = len(outline)
    vertices = [(x, y, z) for y in (front, back) for x, z in outline]
    faces = [tuple(reversed(range(n))), tuple(range(n, n * 2))]
    faces += [(i, (i + 1) % n, (i + 1) % n + n, i + n) for i in range(n)]
    obj = mesh(name, vertices, faces)
    activate(obj)
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.mesh.normals_make_consistent(inside=False)
    bpy.ops.object.mode_set(mode="OBJECT")
    return obj


def cylinder(name, radius, depth, center, color, bevel=0.035, axis="Z"):
    bpy.ops.mesh.primitive_cylinder_add(vertices=48, radius=radius, depth=depth, location=center)
    obj = bpy.context.object
    obj.name = name
    if axis == "Y":
        obj.rotation_euler.x = math.pi / 2
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    return finish(obj, color, bevel, smooth=True)


def join(parts, name, origin):
    bpy.ops.object.select_all(action="DESELECT")
    for part in parts:
        part.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.join()
    obj = bpy.context.object
    obj.name = name
    bpy.context.scene.cursor.location = origin
    bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
    return obj


def parent_keep_world(child, parent):
    bpy.context.view_layer.update()
    matrix = child.matrix_world.copy()
    child.parent = parent
    child.matrix_world = matrix


def taper(z):
    return 1.19 - (z - 0.38) * (0.16 / 2.34)


def wall_block(a, b, z0, z1, side, color, halfwidth=None, thickness=0.22, bevel=0.028):
    # Mitered corners keep the masonry courses continuous on all four sides.
    vertices = []
    for z in (z0, z1):
        h = taper(z) if halfwidth is None else halfwidth
        inner = h - thickness
        for x, y in ((a * h, -h), (b * h, -h),
                     (b * inner, -inner), (a * inner, -inner)):
            angle = side * math.pi / 2
            vertices.append((x * math.cos(angle) - y * math.sin(angle),
                             x * math.sin(angle) + y * math.cos(angle), z))
    obj = mesh("Sandstone course", vertices,
               [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4),
                (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)])
    if side == 0 and halfwidth is None:
        activate(obj)
        mod = obj.modifiers.new("Recessed arched doorway", "BOOLEAN")
        mod.operation = "DIFFERENCE"
        mod.solver = "EXACT"
        mod.object = cutter
        bpy.ops.object.modifier_apply(modifier=mod.name)
    if not obj.data.polygons:
        bpy.data.objects.remove(obj, do_unlink=True)
        return None
    return finish(obj, color, bevel)


def cannon_tube():
    # The profile turns inward at the muzzle and ends deep inside the bore.
    profile = [
        (0.09, 0.335), (-0.10, 0.335), (-1.18, 0.295),
        (-1.25, 0.315), (-1.29, 0.385), (-1.47, 0.385),
        (-1.52, 0.355), (-1.52, 0.238), (-1.47, 0.215),
        (-0.58, 0.20),
    ]
    segments = 48
    vertices = [(r * math.cos(i * 2 * math.pi / segments), y,
                 4.0 + r * math.sin(i * 2 * math.pi / segments))
                for y, r in profile for i in range(segments)]
    faces = [tuple(reversed(range(segments)))]
    colors = [6]
    for j in range(len(profile) - 1):
        for i in range(segments):
            k = (i + 1) % segments
            faces.append((j * segments + i, j * segments + k,
                          (j + 1) * segments + k, (j + 1) * segments + i))
            colors.append(8 if j >= 7 else 7 if j >= 3 else 6)
    faces.append(tuple(range((len(profile) - 1) * segments, len(profile) * segments)))
    colors.append(8)
    obj = mesh("Hollow cannon barrel", vertices, faces)
    activate(obj)
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.mesh.normals_make_consistent(inside=False)
    bpy.ops.object.mode_set(mode="OBJECT")
    color_mesh(obj, 6)
    uv = obj.data.uv_layers.active
    for polygon, color in zip(obj.data.polygons, colors):
        polygon.use_smooth = len(polygon.vertices) == 4 and (polygon.index - 1) // segments != 6
        for loop in polygon.loop_indices:
            uv.data[loop].uv = ((color + 0.5) / len(PALETTE), 0.5)
    return obj


def look_at(obj, target):
    obj.rotation_euler = (Vector(target) - obj.location).to_track_quat("-Z", "Y").to_euler()


SOURCE.mkdir(parents=True, exist_ok=True)
EXPORT.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.render.use_file_extension = True
bpy.context.preferences.filepaths.save_version = 0
scene.unit_settings.system = "METRIC"
scene.unit_settings.scale_length = 1

image = bpy.data.images.new("CannonTowerPalette", width=320, height=32, alpha=True)
image.pixels = [component for _y in range(32) for x in range(320)
                for component in PALETTE[x // 32]]
image.filepath_raw = str(EXPORT / "CannonTowerPalette.png")
image.file_format = "PNG"
image.save()
image.pack()
material = bpy.data.materials.new("CannonTowerMaterial")
material.use_nodes = True
nodes = material.node_tree.nodes
shader = nodes.get("Principled BSDF")
texture = nodes.new("ShaderNodeTexImage")
texture.image = image
texture.interpolation = "Closest"
material.node_tree.links.new(texture.outputs["Color"], shader.inputs["Base Color"])
invert = nodes.new("ShaderNodeMath")
invert.operation = "SUBTRACT"
invert.inputs[0].default_value = 1
material.node_tree.links.new(texture.outputs["Alpha"], invert.inputs[1])
material.node_tree.links.new(invert.outputs[0], shader.inputs["Roughness"])

parts = []
parts.append(cube("Foundation core", (0, 0, 0.2125), (2.65, 2.65, 0.425), 0, 0.025))
for side in range(4):
    for index in range(3):
        a = -1 + index * 2 / 3 + 0.002
        b = -1 + (index + 1) * 2 / 3 - 0.002
        obj = wall_block(a, b, 0.015, 0.44, side, RNG.randrange(4),
                         halfwidth=1.39, thickness=0.40, bevel=0.06)
        obj.name = "Foundation stone"
        parts.append(obj)

outline = [(-0.41, 0.36), (0.41, 0.36), (0.41, 1.48)]
outline += [(0.41 * math.cos(i * math.pi / 24),
             1.48 + 0.41 * math.sin(i * math.pi / 24)) for i in range(1, 25)]
cutter = prism("Doorway cutter", outline, -1.6, -0.81)
core = cube("Mortar core", (0, 0, 1.54), (2.0, 2.0, 2.32), 4, 0.02)
activate(core)
mod = core.modifiers.new("Door recess", "BOOLEAN")
mod.operation = "DIFFERENCE"
mod.object = cutter
bpy.ops.object.modifier_apply(modifier=mod.name)
parts.append(core)
for course in range(5):
    z0 = 0.40 + course * 0.462
    z1 = z0 + 0.454
    divisions = [-1, -0.34, 0.34, 1] if course % 2 == 0 else [-1, -0.64, 0, 0.64, 1]
    for side in range(4):
        for a, b in zip(divisions, divisions[1:]):
            block = wall_block(a + 0.004, b - 0.004, z0, z1, side, RNG.randrange(4))
            if block:
                parts.append(block)
bpy.data.objects.remove(cutter, do_unlink=True)
door = prism("Warm inset door", outline, -0.875, -0.81)
parts.append(finish(door, 5, 0.014))
for x in (-0.505, 0.505):
    parts.append(cube("Arch jamb", (x, -1.08, 0.96), (0.23, 0.44, 1.15), 2, 0.027))
for i in range(7):
    a = i * math.pi / 7 + 0.008
    b = (i + 1) * math.pi / 7 - 0.008
    outline = [(radius * math.cos(angle), 1.48 + radius * math.sin(angle))
               for radius, angle in ((0.41, a), (0.60, a), (0.60, b), (0.41, b))]
    parts.append(finish(prism("Arch voussoir", outline, -1.29, -1.045), 2, 0.017))

parts.append(cube("Overhanging parapet ledge", (0, 0, 2.84),
                  (2.73, 2.73, 0.30), 2, 0.06))
for side in range(4):
    obj = cube("Low parapet wall", (0, -1.14, 3.02), (2.65, 0.45, 0.22), 2, 0.04)
    angle = side * math.pi / 2
    obj.location = (1.14 * math.sin(angle), -1.14 * math.cos(angle), 3.02)
    obj.rotation_euler.z = angle
    parts.append(obj)
for x in (-1.10, 1.10):
    for y in (-1.10, 1.10):
        parts.append(cube("Corner battlement", (x, y, 3.22), (0.54, 0.54, 0.57), 2, 0.055))
for side in range(4):
    angle = side * math.pi / 2
    obj = cube("Middle battlement", (0, 0, 3.17), (0.48, 0.46, 0.46), 2, 0.05)
    obj.location = (1.14 * math.sin(angle), -1.14 * math.cos(angle), 3.17)
    obj.rotation_euler.z = angle
    parts.append(obj)
tower = join(parts, "TowerBase", (0, 0, 0))

mount = join([
    cylinder("Terracotta turntable", 0.66, 0.22, (0, 0, 3.18), 5, 0.045),
    cube("Cannon support", (0, 0.18, 3.53), (0.47, 0.52, 0.52), 6, 0.025),
], "CannonMount", (0, 0, 3.08))
cannon = join([
    cannon_tube(),
    cylinder("Rounded breech", 0.425, 0.71, (0, 0.39, 4.0), 6, 0.08, "Y"),
    cylinder("Copper barrel band", 0.447, 0.16, (0, -0.005, 4.0), 9, 0.024, "Y"),
], "Cannon", (0, 0.18, 4.0))
root = bpy.data.objects.new("CannonTower", None)
scene.collection.objects.link(root)
parent_keep_world(tower, root)
parent_keep_world(mount, root)
parent_keep_world(cannon, mount)
muzzle = bpy.data.objects.new("Muzzle", None)
scene.collection.objects.link(muzzle)
muzzle.location = (0, -1.53, 4.0)
muzzle.rotation_euler.x = -math.pi / 2
parent_keep_world(muzzle, cannon)
root["Unity usage"] = "Rotate CannonMount around local Y for yaw; Cannon around local X for elevation."
root["Scale"] = "Meters. Ground origin. Approximately 2.8 m wide and 4.43 m tall."
cannon["Pivot"] = "Barrel center at trunnion; independent pitch object."
mount["Pivot"] = "Centered vertical yaw axis; carries support and Cannon."

model_objects = [root, tower, mount, cannon, muzzle]
# Author with Blender +Y forward so the Unity export faces +Z.
turn = Matrix.Rotation(math.pi, 4, "Z")
for obj in (tower, mount, cannon):
    obj.data.transform(turn)
    obj.location = turn @ obj.location
muzzle.location = turn @ muzzle.location
bpy.context.view_layer.update()
bpy.ops.object.select_all(action="DESELECT")
export_objects = {}
to_y_up = Matrix.Rotation(-math.pi / 2, 4, "X")
for obj in model_objects:
    name = obj.name
    local_position = obj.matrix_local.translation.copy()
    obj.name = name + "_BlenderSource"
    data = None
    if obj.type == "MESH":
        data = obj.data.copy()
        data.transform(to_y_up)
    copy = bpy.data.objects.new(name, data)
    scene.collection.objects.link(copy)
    copy.location = to_y_up @ local_position
    export_objects[obj] = copy
for obj, copy in export_objects.items():
    copy.parent = export_objects.get(obj.parent)
    copy.select_set(True)
bpy.context.view_layer.objects.active = export_objects[root]
# Convert mesh coordinates and local pivots explicitly; FBX's experimental
# space baking does not reliably preserve meshes parented to other meshes.
bpy.ops.export_scene.fbx(
    filepath=str(EXPORT / "CannonTower.fbx"), use_selection=True,
    object_types={"MESH", "EMPTY"}, axis_forward="-Z", axis_up="Y",
    use_space_transform=False, bake_space_transform=False,
    apply_scale_options="FBX_SCALE_UNITS", use_mesh_modifiers=True,
    mesh_smooth_type="OFF", use_tspace=False, add_leaf_bones=False,
    bake_anim=False, path_mode="RELATIVE", embed_textures=False,
)
for obj, copy in export_objects.items():
    name = copy.name
    data = copy.data
    bpy.data.objects.remove(copy, do_unlink=True)
    if data is not None:
        bpy.data.meshes.remove(data)
    obj.name = name

studio = bpy.data.collections.new("Preview Studio (not exported)")
scene.collection.children.link(studio)


def studio_object(obj):
    for collection in list(obj.users_collection):
        collection.objects.unlink(obj)
    studio.objects.link(obj)


ground = cube("Studio ground", (0, 0, -0.075), (200, 200, 0.12), 2, 0)
ground.data.materials.clear()
white = bpy.data.materials.new("Studio white")
white.diffuse_color = (0.95, 0.95, 0.95, 1)
white.use_nodes = True
white.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.95, 0.95, 0.95, 1)
white.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = 0.8
ground.data.materials.append(white)
studio_object(ground)
for name, location, power, size in [
    ("Large soft key", (3.5, 4.5, 7), 900, 4),
    ("Soft fill", (-4, 1, 5), 350, 4),
    ("Top rim", (-1, -4, 7), 450, 3),
]:
    bpy.ops.object.light_add(type="AREA", location=location)
    light = bpy.context.object
    light.name = name
    light.data.energy = power
    light.data.shape = "DISK"
    light.data.size = size
    look_at(light, (0, 0, 2))
    studio_object(light)
bpy.ops.object.camera_add(location=(-6.8, 9.5, 6.3))
camera = bpy.context.object
camera.name = "Reference view"
camera.data.type = "ORTHO"
camera.data.ortho_scale = 6.1
look_at(camera, (0, 0.12, 2.12))
studio_object(camera)
scene.camera = camera
scene.world = bpy.data.worlds.new("Soft studio world")
scene.world.use_nodes = True
scene.world.node_tree.nodes["Background"].inputs[0].default_value = (0.82, 0.85, 0.9, 1)
scene.world.node_tree.nodes["Background"].inputs[1].default_value = 0.7
scene.render.engine = "CYCLES"
scene.cycles.samples = 64
scene.cycles.use_denoising = True
scene.render.resolution_x = 1000
scene.render.resolution_y = 1000
scene.render.resolution_percentage = 100
scene.view_settings.view_transform = "AgX"
scene.render.image_settings.file_format = "PNG"
scene.render.filepath = str(SOURCE / "CannonTowerPreview.png")
scene.cursor.location = (0, 0, 0)
activate(cannon)
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type == "VIEW_3D":
            area.spaces.active.region_3d.view_distance = 7.5
            area.spaces.active.region_3d.view_location = (0, 0, 2.1)
            area.spaces.active.region_3d.view_rotation = camera.rotation_euler.to_quaternion()
            area.spaces.active.shading.color_type = "TEXTURE"
studio.hide_viewport = True
report = {}
for obj in (tower, mount, cannon):
    obj.data.calc_loop_triangles()
    assert obj.data.uv_layers.active
    assert all(math.isfinite(component) for vertex in obj.data.vertices for component in vertex.co)
    assert (obj.scale - Vector((1, 1, 1))).length < 0.0001
    report[obj.name] = {
        "triangles": len(obj.data.loop_triangles),
        "vertices": len(obj.data.vertices),
        "origin": list(obj.matrix_world.translation),
        "parent": obj.parent.name,
    }
assert cannon.parent == mount and mount.parent == root and tower.parent == root
assert (mount.matrix_world.translation - Vector((0, 0, 3.08))).length < 0.0001
bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE / "CannonTower.blend"))
bpy.ops.render.render(write_still=True)
print("CANNON_TOWER_GENERATED", json.dumps(report))
