// How to use the models of CM.Art. For everybody who calls IArt.Create.
//
// ALL MODELS
//   Size is in real metres, scale 1. Pivot = on the ground in the middle. The front looks to +Z (a unit walks to +Z).
//   Exceptions: buildings have their door at -Z (so with 0 quarter turns the player, who looks north, sees the door);
//   things for the wall (room.window, room.calendar) have the pivot in the middle of their back, front = +Z away from the wall.
//   Moving parts are child objects. Find them with transform.Find("name") (direct children) or by a search.
//   Names that begin with "spot." are empty places for other things: position AND rotation are meant.
//   ShaderNames.SetLook(go, glow, grey, tint) works on every model: glow = can be used, grey = dust, age, the Fading.
//   Vertex colours are LINEAR numbers in all CM shaders. For a hex colour write  new Color(..).linear .
//   Alpha of CM/Painted and CM/Unit: 1 = normal, 0 = shines by itself (no shadow on it). Leave it at 1 in your own meshes.
//   Own meshes with CM/Painted need no more than positions, normals and colours.
//   Painted materials (wood, stone, cloth, ...) lie on the models since the second version. They come from uv channel 4 and 5, or, in meshes that
//     CM.World joins, packed in the first uv. A mesh without these numbers is painted plainly as before.
//   Most models carry detail levels (Mesh LOD): Unity picks fewer triangles for far away by itself. To count: mesh.GetIndexCount(part, 0) is the nearest level.
//   OLD MODELS   Create("first." + id) still gives every model of the first version, for example "first.unit.archer".
//
// UNITS   SetUnitAnimation(unit, activity, phase01, team, hitFlash01)
//   Idle, Walk, Gather, Carry, Build, Held, Stunned: phase01 runs round and round, 0 and 1 are the same picture.
//     Walk and Carry: one round = two steps. Good speed: metres walked / 1.5 for people, / 3 for riders, / 4 for the troll.
//     Gather and Build: one round = one stroke, the tool hits at 0.5. Good: 1.2 s. Idle, Held, Stunned: 2 s, 1 s, 1.5 s.
//   Attack: one round = one attack, the hit (or the shot) is at 0.5. 0 and 1 are the same picture.
//   Dying: 0 = standing, 1 = lying. Do not repeat it.
//   nature.sheep moves with the same call (Walk: metres / 1.0).
//   Without a call a unit stands still in the colours of its own side. Hair, skin and size differ a little by themselves.
//
// ROOM   Build it from room.shell: it has a "spot." for each thing, with the same id, for example
//     var shell = art.Create("room.shell", parent);
//     foreach (string id in ...) art.Create(id, shell.transform.Find("spot." + id));
//   The floor is 3.2 (X) x 3.6 (Z) m, middle at 0,0,0. Desk and window at the +Z wall, shelf at +X, bed at -X, door and fridge at -Z.
//   spot.room.chair is where the player sits. Further: spot.room.pizzabox.1 .. 6 and spot.room.can.1 .. 12 for the ten years.
//     room.window    child "view" (the picture outside, shines: change it with SetLook on that child), "rain"
//     room.monitor   child "screen": flat, 0.62 x 0.35 m, front +Z, uv 0..1. Give it your own material or put text in front of it.
//     room.fridge    child "door" (turn it: localRotation = Euler(0, 0 .. 110, 0), a positive turn opens it to the front), in it "handle" (empty, where to take hold);
//                    child "inside" (shines cold; off while the door is closed), "spot.room.can" for the last can
//     room.lamp      child "bulb" (empty, put the light there)
//     room.calendar  children "page.1" .. "page.10", page.1 in front
//     room.can, room.photo, room.letter, room.pizzabox: small, made to be held. Pivot under them, the photo stands, letter and box lie.
//
// GODDESS   goddess.ysmere moves by itself (breath, hair, lights, blinking). From outside:
//     ysmere.SendMessage("SetKneel", 0..1f)      0 = stands, eyes at 2.42 m; 1 = on one knee, eyes at 1.45 m
//     ysmere.SendMessage("SetTalk", 0..1f)       hands and mouth move while she speaks
//     ysmere.SendMessage("SetOffer", 0..1f)      opens both hands to the front (S9)
//     ysmere.SendMessage("SetCracks", 0..1f)     grey glass on the forearms, 0.35 at the start
//     TRAP: a written 0f picks another SendMessage of Unity and nothing happens. Write SendMessage("SetKneel", (object)0f) or give a variable.
//     ysmere.SendMessage("LookAtPoint", Vector3) world position her head turns to
//     children "spot.light.1" .. "spot.light.7": the places of the seven lights behind her (they go round). The lights themselves
//     are the children "light.1" .. "light.7" in there; switch one off when it goes to its stone.
//
// LIGHT   The room is made for lamps only: switch the sun of the valley off while the room is shown. room.shell blocks light from outside.
//
// BUILDINGS   building.hall has the child "heart", the red light in the hearth in front of the door: scale it with the heartbeat of the hero.
//
//   Side: call SetUnitAnimation(building, Activity.Idle, 0, team, hitFlash01) once, and again when it is hit. Banners, flags and awnings then have the
//     colour of the side. Without a call they are red.
//   Movement (IArtMotion, the same object as IArt): SetBuildingMotion(go, Rising | Walking | Settling, phase01) every picture while it moves, Fixed at the end.
//     Walking: one round = two steps, about 2 m. The points are moved by the graphics card, the shape under it stays.
//   Gates (building.gate, thorngate, stonegate, spikegate): children "leaf.l" and "leaf.r" with their hinges in their pivot. SetGate(go, 0 .. 1) turns them.
//   root.feet: the walking roots under a Liraen building. beast.giant: the animal under a Gorrak building, child "back" = where the building stands.
//
// JOINING MESHES   Meshes stay readable. If you join them, also copy uv channel 3 (Vector4): brush strokes, shine and movement in the wind.
//
// SHRINE, GIFTS
//     shrine.stone   1.1 m high, child "spot.gift" on top. gift.1 .. gift.7 are about 0.25 m high and move by themselves.
//     shrine.banner  3 m, old and broken; seven different ones in turn (shrine.banner.1 .. 7 = always the same one)
//
// HANDS   26 child objects with the names of HandJoint, directly under the root. Rest rotation of a joint: +Z to the finger tip, +Y out of
//   the back of the hand (as in XR Hands). Gift looks and .ghost use the same joints.
//
// MORE IDS, not in ArtIds.All, free to use
//     unit.child  prop.straw (straw figure of the tutorial)  prop.arrow  prop.slingstone  prop.meteor  (these three fly to +Z)
//     building.site.6 .8 .10 .12 .4 (posts and planks round a building of that size)  building.rubble.6 .. (what is left of it)
//     nature.stump  nature.log  nature.grass  nature.flowers  nature.reed
//     prop.mill (child "sails", turn it round Z)  prop.washing  prop.fence  prop.cart  prop.well  prop.campfire
//     shrine.floor (round stone floor with two steps, 8.8 m wide, you stand 0.36 m up: that is also its highest point)
//     prop.smoke, prop.smoke.dark: smoke of a chimney or a fire, 3.2 m high, foot at 0, moves by itself with the wind (thin veils, no balls)
//     beast.giant  root.feet  (see BUILDINGS)
//     shrine.arch (4.8 m high, broken, put it on the floor; its front is +Z)
namespace CM.Art { }
